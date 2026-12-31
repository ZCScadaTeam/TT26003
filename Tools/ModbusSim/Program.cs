using System.Net;
using System.Net.Sockets;
using System.Text;

// THA26003 ModbusTCP 从站模拟器（PLC 侧）：
//   监听 502，支持功能码 03（读保持寄存器）/ 06（写单寄存器）/ 16（写多寄存器）。
//   实现三站交互 + 数据区冻结契约，用于脱机验证上位机的整条链路：
//     打码触发 → 上位机写内容到 %MW10420 → 打码结果 %MW10502
//     读码触发 → 上位机写读到的码到 %MW10560 → 读码结果 %MW10522
//     上传触发（同时冻结数据区）→ 上位机分段读 10002~10379 → 上传结果 %MW10532 → 解冻
//   交互：回车/空格 = 自动循环一轮；m/s/u = 单独置某站触发；d = 换一件新数据；q = 退出
internal static class Program
{
	private const int RegSize = 65536;
	private static readonly ushort[] Regs = new ushort[RegSize];

	/// <summary>
	/// PLC 编程 %MW → Modbus 寄存器号。
	/// 协议 Rev.2 已把全部地址压到 %MW10560 以内（均 ≤65535）→ 直接直传，无需换算。
	/// 上位机侧同样默认直传（AppConfig.ModbusAddressRules 为空）。
	/// </summary>
	private static int R(int mw) => mw;

	// 站地址（%MW 编程地址 → Modbus 寄存器）
	private static readonly int A_MarkTrig = R(10500);
	private static readonly int A_MarkRes = R(10502);
	/// <summary>PLC 给本次打码件的穴号（1 WORD 数字），打码触发 10500 时由上位机读取。</summary>
	private static readonly int A_MarkCavity = R(10800);
	private static readonly int A_ScanTrig = R(10520);
	private static readonly int A_ScanRes = R(10522);
	private static readonly int A_UploadTrig = R(10700);
	private static readonly int A_UploadRes = R(10702);
	/// <summary>针高数据采集触发 / 完成（%MW10704 / %MW10706，独立通道，只采上/下针高 30 点）。</summary>
	private static readonly int A_PinHeightTrig = R(10704);
	private static readonly int A_PinHeightRes = R(10706);
	private static readonly int A_MarkEcho = R(10420);
	private static readonly int A_ScanEcho = R(10560);
	private static readonly int A_PlcContent = R(10540);
	/// <summary>PLC 附带前站镭码内容（%MW10580，40 WORD = 80 字节 ASCII）：读码站比对用。</summary>
	private static readonly int A_PlcCode = R(10580);
	private const int PlcCodeWords = 40;
	private static readonly int A_Heartbeat = R(20502);

	// 数据区
	private static readonly int A_Result = R(10002);
	private static readonly int A_TopPin = R(10022);    // 15 点 × 2 WORD = 30
	private static readonly int A_BotPin = R(10122);    // 30
	// 针高数据采集专用区（仅 10704 触发时读）：%MW11002 上 / %MW11102 下，各 15 点 × 2 WORD = 30
	private static readonly int A_PinHeightTop = R(11002);
	private static readonly int A_PinHeightBot = R(11102);
	private static readonly int A_TopPos = R(10220);    // 15 点 × 2 字段 × 2 WORD = 60
	private static readonly int A_BotPos = R(10320);    // 60

	/// <summary>数据区冻结标志：上位机置 10530=1 后冻结，回写 10532≠0 后解冻。</summary>
	private static volatile bool _frozen;
	/// <summary>--mismatch：读码触发时给 %MW10580 写一个与打码内容不同的码（验证"错码"判定）。</summary>
	private static volatile bool _mismatch;
	/// <summary>--burst：打码与读码触发**同时**置位（验证上位机作业队列的排队行为）。</summary>
	private static volatile bool _burst;
	/// <summary>--field-order：按现场时序跑一轮（打码 → 上传 → 读码 → 针高采集）。
	/// 默认时序是 打码 → 读码 → 上传；现场日志里上传触发早于读码触发（读码晚约 1.5s，靠补读回填）。</summary>
	private static volatile bool _fieldOrder;
	private static readonly object Gate = new();
	private static int _partNo;
	private static int _lastPrintedRes = -1;

	private static void Main(string[] args)
	{
		var autoCycle = args.Contains("--auto");
		_mismatch = args.Contains("--mismatch");
		_burst = args.Contains("--burst");
		_fieldOrder = args.Contains("--field-order");
		var port = 502;
		var pi = Array.IndexOf(args, "--port");
		if (pi >= 0 && pi + 1 < args.Length && int.TryParse(args[pi + 1], out var p)) port = p;
		BuildPartData(++_partNo);

		var listener = new TcpListener(IPAddress.Any, port);
		listener.Start();
		PrintBanner();
		Console.WriteLine($"[SIM] 监听端口 {port}");
		_ = Task.Run(() => AcceptLoop(listener));

		if (autoCycle)
		{
			Console.WriteLine("[SIM] --auto：每 3 秒自动跑一轮；**每第 3 件为无码上传**（只触发采集，不打码/不扫码）");
			var cycle = 0;
			while (true)
			{
				RunOneCycle(noCode: ++cycle % 3 == 0);
				Thread.Sleep(3000);
			}
		}

		while (true)
		{
			var key = Console.ReadKey(true).KeyChar;
			switch (key)
			{
				case 'q': return;
				case '\r' or '\n' or ' ': RunOneCycle(); break;
				case 'n': RunOneCycle(noCode: true); break;   // 无码上传（不打码/不扫码）
				case 'm': SetTrigger(A_MarkTrig, "打码"); break;
				case 's': SetTrigger(A_ScanTrig, "读码"); break;
				case 'u': SetTrigger(A_UploadTrig, "上传"); break;
				case 'p': SetTrigger(A_PinHeightTrig, "针高采集"); break;
				case 'd': BuildPartData(++_partNo); break;
				case 'f': Console.WriteLine($"[SIM] 数据区冻结状态 = {_frozen}"); break;
			}
		}
	}

	private static void PrintBanner()
	{
		Console.WriteLine("=== THA26003 PLC 模拟器（ModbusTCP；上位机用汇川 InovanceTcpNet 连接）===");
		Console.WriteLine("  [回车/空格] 自动跑一轮（打码→读码→上传）");
		Console.WriteLine("  [m] 置打码触发 10500=1   [s] 置读码触发 10520=1   [u] 置上传触发 10530=1");
		Console.WriteLine("  [p] 置针高数据采集触发 10704=1（只回上/下针高；完成后上位机复位 10704 并写 10706=1）");
		Console.WriteLine("  [n] 无码上传一轮（不打码/不扫码，只触发采集）");
		Console.WriteLine("  [--mismatch] 启动参数：读码触发时把 %MW10580 写成不同的码（验证错码判定）");
		Console.WriteLine("  [--field-order] 启动参数：按现场时序（打码→上传→读码→针高采集）跑一轮");
		Console.WriteLine("  [d] 换一件新数据（重新生成测量值）   [f] 查看冻结状态   [q] 退出");
		Console.WriteLine("  数据区(Rev.2)：%MW10002 结果字 / %MW10022 上针高15 / %MW10122 下针高15 / %MW10220 上位置度16X/Y / %MW10320 下位置度16X/Y");
		Console.WriteLine("  针高数据采集专用区：%MW11002~11031 上针高15点 / %MW11102~11131 下针高15点（仅 10704 触发时读）");
		Console.WriteLine($"  打码穴号：%MW10800（每件轮换 1~12，上位机在 10500 触发时读取）");
		Console.WriteLine($"  地址映射：%MW10500→寄存器{A_MarkTrig}  %MW10002→寄存器{A_Result}  %MW20502→寄存器{A_Heartbeat}");
		Console.WriteLine($"  读码站比对：%MW10580 为 PLC 附带前站镭码（40WORD），读码触发时自动从 %MW10420 搬运过来");
		Console.WriteLine();
	}

	private static void AcceptLoop(TcpListener listener)
	{
		while (true)
		{
			var client = listener.AcceptTcpClient();
			_ = Task.Run(() => HandleClient(client));
		}
	}

	// ============================================================
	// 交互：跑一轮完整流程
	// ============================================================

	private static void RunOneCycle(bool noCode = false)
	{
		BuildPartData(++_partNo);

		Console.WriteLine($"\n[SIM] ---------- 第 {_partNo} 件开始 ----------");
		if (!noCode)
		{
			// noCode = true：跳过打码与读码，只触发采集上传
			//（模拟"前面工位 NG 的产品不扫码但要上传"）
			if (_burst)
			{
				// 打码与读码触发同时置位：上位机是单消费者串行处理，后入队的那个必然排队
				Console.WriteLine("[SIM] --burst：打码 + 读码触发同时置位");
				lock (Gate)
				{
					CopyWordArea(A_MarkEcho, A_PlcCode, PlcCodeWords);
					Regs[A_MarkTrig] = 1;
					Regs[A_ScanTrig] = 1;
				}
				if (!WaitResult(A_MarkRes, "打码")) { Console.WriteLine("[SIM] 打码站超时（15s）"); return; }
				if (!WaitResult(A_ScanRes, "读码")) { Console.WriteLine("[SIM] 读码站超时（15s）"); return; }
			}
			else
			{
				if (!WaitStation(A_MarkTrig, A_MarkRes, "打码")) { Console.WriteLine("[SIM] 打码站超时（15s）"); return; }
				if (!_fieldOrder)
				{
					if (!WaitStation(A_ScanTrig, A_ScanRes, "读码")) { Console.WriteLine("[SIM] 读码站超时（15s）"); return; }
				}
			}
		}
		if (!WaitStation(A_UploadTrig, A_UploadRes, "上传")) { Console.WriteLine("[SIM] 上传站超时（15s）"); return; }
		if (!noCode && _fieldOrder)
		{
			// 现场时序：上传落库之后才触发读码（读码成功走「补读回填」写回本件记录）
			if (!WaitStation(A_ScanTrig, A_ScanRes, "读码")) { Console.WriteLine("[SIM] 读码站超时（15s）"); return; }
		}
		if (!WaitStation(A_PinHeightTrig, A_PinHeightRes, "针高采集")) { Console.WriteLine("[SIM] 针高数据采集超时（15s）"); return; }
		Console.WriteLine($"[SIM] ---------- 第 {_partNo} 件结束 ----------\n");
	}

	/// <summary>只等结果位出现（触发位已由 --burst 一次性置好），不再置触发。</summary>
	private static bool WaitResult(int resAddr, string name)
	{
		var deadline = DateTime.Now.AddSeconds(15);
		while (DateTime.Now < deadline)
		{
			var res = Regs[resAddr];
			if (res != 0)
			{
				lock (Gate)
				{
					Console.WriteLine($"[SIM] {name}站结果 = {res}  {Describe(name, res)}");
					Regs[resAddr] = 0;
				}
				return true;
			}
			Thread.Sleep(50);
		}
		return false;
	}

	/// <summary>置触发位 → 等上位机回写结果 → 清结果位；上传站按契约冻结/解冻数据区。</summary>
	private static bool WaitStation(int trigAddr, int resAddr, string name)
	{
		SetTrigger(trigAddr, name);
		var deadline = DateTime.Now.AddSeconds(15);
		while (DateTime.Now < deadline)
		{
			var res = Regs[resAddr];
			if (res != 0)
			{
				lock (Gate)
				{
					Console.WriteLine($"[SIM] {name}站结果 = {res}  {Describe(name, res)}"
						+ (name == "打码" ? $"  内容={ReadAscii(A_MarkEcho, 40)}" : "")
						+ (name == "读码" ? $"  码={ReadAscii(A_ScanEcho, 20)}" : ""));
					Regs[resAddr] = 0;
					if (name == "上传") _frozen = false;
				}
				return true;
			}
			Thread.Sleep(50);
		}
		return false;
	}

	private static void SetTrigger(int addr, string name)
	{
		lock (Gate)
		{
			// 读码触发前，把打码站回写到 %MW10420 的内容搬到 %MW10580 ——
			// 模拟"前站镭雕好的码随产品搬运到读码站"，上位机会拿枪码与它比对。
			if (addr == A_ScanTrig)
			{
				CopyWordArea(A_MarkEcho, A_PlcCode, PlcCodeWords);
				if (_mismatch)
				{
					WriteAscii(A_PlcCode, "999999999999999999", PlcCodeWords);
					Console.WriteLine("[SIM] --mismatch：%MW10580 故意写入不同的码（验证错码判定）");
				}
				var carried = ReadAscii(A_PlcCode, PlcCodeWords);
				Console.WriteLine($"[SIM] PLC附带前站镭码 %MW10580 = {carried}");
			}

			Regs[addr] = 1;
			if (name == "上传")
			{
				_frozen = true;   // 契约：置 10530=1 的同一时刻冻结数据区
				Console.WriteLine("[SIM] 上传触发 → 数据区已冻结（收到 10532 后解冻）");
			}
		}
	}

	private static string Describe(string name, int res) => name switch
	{
		"打码" => res switch
		{
			1 => "(打码OK)", 2 => "(打标机NG)", 3 => "(回执超时)",
			4 => "(码生成失败)", 5 => "(MES异常)", 6 => "(回执内容不符)", _ => "",
		},
		"读码" => res switch
		{
			1 => "(读码OK)", 2 => "(未扫到)", 3 => "(重码)",
			4 => "(错码)", 5 => "(枪异常)", 6 => "(MES异常)", _ => "",
		},
		"针高采集" => res switch { 1 => "(落库OK)", 2 => "(落库失败)", _ => "" },
		_ => res switch { 1 => "(落库OK)", 2 => "(数据NG)", 3 => "(失败)", _ => "" },
	};

	// ============================================================
	// 数据区构造
	// ============================================================

	private static void BuildPartData(int partNo)
	{
		lock (Gate)
		{
			if (_frozen)
			{
				Console.WriteLine("[SIM] 数据区已冻结，忽略本次数据刷新（等上位机回写上传结果）");
				return;
			}

			WriteU16(A_Result, 1);          // 导通耐压 OK
			WriteU16(A_Result + 2, 1);      // 针高 OK
			WriteU16(A_Result + 4, partNo % 3 == 0 ? (ushort)2 : (ushort)1); // 每 3 件造一个位置度 NG
			WriteU16(A_MarkCavity, (ushort)((partNo - 1) % 12 + 1)); // 每件轮换穴号 1~12

			for (int i = 0; i < 15; i++)
			{
				// 针高：PLC 侧 DINT（÷1000 显示）—— 2115 → 2.115
				// 字序 CDAB（低字在前）= 上位机默认口径 PinHeightFormat=Int32Cdab
				WriteInt32LoHi(A_TopPin + i * 2, 2115 + i);
				WriteInt32LoHi(A_BotPin + i * 2, 3446 + i);
				// 针高数据采集专用区（同一组数值，单独一套地址，供 %MW10704 触发时读取）
				WriteInt32LoHi(A_PinHeightTop + i * 2, 2115 + i);
				WriteInt32LoHi(A_PinHeightBot + i * 2, 3446 + i);
			}
			for (int i = 0; i < 15; i++)   // 位置度有效点数 15（PIN16 为协议预留，不写）
			{
				WriteFloatCdab(A_TopPos + i * 4, (float)(0.100 + i * 0.010));
				WriteFloatCdab(A_TopPos + i * 4 + 2, (float)(0.200 + i * 0.010));
				WriteFloatCdab(A_BotPos + i * 4, (float)(1.100 + i * 0.010));
				WriteFloatCdab(A_BotPos + i * 4 + 2, (float)(1.200 + i * 0.010));
			}
			Console.WriteLine($"[SIM] 已生成第 {partNo} 件测量数据（上针高 {Regs[A_TopPin]:X4}… / 位置度结果 {Regs[A_Result + 4]}）");
		}
	}

	// ============================================================
	// Modbus TCP 服务端
	// ============================================================

	private static void HandleClient(TcpClient client)
	{
		Console.WriteLine($"[SIM] 上位机接入 {client.Client.RemoteEndPoint}");
		try
		{
			var stream = client.GetStream();
			var buf = new byte[260];
			while (client.Connected)
			{
				if (!ReadExactly(stream, buf, 0, 7)) break;
				var txId = (ushort)((buf[0] << 8) | buf[1]);
				var len = (ushort)((buf[4] << 8) | buf[5]);
				if (len < 2 || len > 253) break;
				if (!ReadExactly(stream, buf, 7, len - 1)) break;

				var fc = buf[7];
				var unitId = buf[6];
				byte[] resp;
				switch (fc)
				{
					case 3:
					{
						var start = (buf[8] << 8) | buf[9];
						var qty = (buf[10] << 8) | buf[11];
						if (qty is < 1 or > 125)
						{
							resp = Exception(fc, 3);
							break;
						}
						lock (Gate)
						{
							var data = new byte[qty * 2];
							for (int i = 0; i < qty; i++)
							{
								var a = start + i;
								var v = a < RegSize ? Regs[a] : (ushort)0;
								data[i * 2] = (byte)(v >> 8);
								data[i * 2 + 1] = (byte)(v & 0xFF);
							}
							resp = new byte[9 + data.Length];
							resp[7] = 3;
							resp[8] = (byte)data.Length;
							Array.Copy(data, 0, resp, 9, data.Length);
						}
						Console.WriteLine($"[SIM] FC03 读 {start} 长度 {qty}" + (qty > 8 ? "（数据区分段读）" : ""));
						break;
					}
					case 6:
					{
						var addr = (buf[8] << 8) | buf[9];
						var value = (ushort)((buf[10] << 8) | buf[11]);
						lock (Gate)
						{
							if (addr < RegSize) Regs[addr] = value;
							OnWrite(addr, 1);
						}
						resp = new byte[12];
						Array.Copy(buf, resp, 12);
						Console.WriteLine($"[SIM] FC06 写 {addr} = {value}{HintFor(addr)}");
						break;
					}
					case 16:
					{
						var addr = (buf[8] << 8) | buf[9];
						var qty = (buf[10] << 8) | buf[11];
						lock (Gate)
						{
							for (int i = 0; i < qty; i++)
							{
								var a = addr + i;
								if (a < RegSize) Regs[a] = (ushort)((buf[13 + i * 2] << 8) | buf[14 + i * 2]);
							}
							OnWrite(addr, qty);
						}
						resp = new byte[12];
						resp[7] = 16;
						resp[8] = (byte)(addr >> 8);
						resp[9] = (byte)(addr & 0xFF);
						resp[10] = (byte)(qty >> 8);
						resp[11] = (byte)(qty & 0xFF);
						Console.WriteLine($"[SIM] FC16 写 {addr} 长度 {qty}{HintFor(addr)}");
						break;
					}
					default:
						resp = Exception(fc, 1);
						break;
				}

				resp[0] = (byte)(txId >> 8);
				resp[1] = (byte)(txId & 0xFF);
				resp[2] = 0;
				resp[3] = 0;
				resp[4] = (byte)((resp.Length - 6) >> 8);
				resp[5] = (byte)((resp.Length - 6) & 0xFF);
				resp[6] = unitId;
				stream.Write(resp);
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine($"[SIM] 连接异常: {ex.Message}");
		}
		finally
		{
			client.Close();
			Console.WriteLine("[SIM] 上位机断开");
		}
	}

	/// <summary>上位机写入时的提示（把关键地址翻译成人话，方便肉眼核对链路）。</summary>
	private static void OnWrite(int addr, int qty)
	{
		if (addr == A_MarkEcho)
			Console.WriteLine($"[SIM]   ← 上位机回写打码内容：{ReadAscii(A_MarkEcho, 40)}");
		else if (addr == A_ScanEcho)
			Console.WriteLine($"[SIM]   ← 上位机回写读到的码：{ReadAscii(A_ScanEcho, 20)}");
		else if (addr == A_MarkTrig && Regs[addr] == 0)
			Console.WriteLine("[SIM]   ← 上位机已复位打码触发位");
		else if (addr == A_ScanTrig && Regs[addr] == 0)
			Console.WriteLine("[SIM]   ← 上位机已复位读码触发位");
		else if (addr == A_UploadTrig && Regs[addr] == 0)
			Console.WriteLine("[SIM]   ← 上位机已复位上传触发位（数据区仍冻结，等回写 10532）");
		else if (addr == A_PinHeightTrig && Regs[addr] == 0)
			Console.WriteLine("[SIM]   ← 上位机已复位针高数据采集触发位 10704（完成后才复位）");
		else if (addr == A_PinHeightRes && Regs[addr] != 0)
			Console.WriteLine($"[SIM]   ← 上位机写针高数据采集完成 10706={Regs[addr]}");
		else if (addr == A_Heartbeat)
		{
			// 心跳每 0.5s 一次，不逐条打印
		}
	}

	private static string HintFor(int addr)
	{
		if (addr == A_MarkEcho) return "（打码内容回写）";
		if (addr == A_MarkRes) return "（打码结果）";
		if (addr == A_ScanEcho) return "（读码内容回写）";
		if (addr == A_ScanRes) return "（读码结果）";
		if (addr == A_UploadRes) return "（上传结果 → 解冻数据区）";
		if (addr == A_Heartbeat) return "（心跳）";
		if (addr == A_MarkTrig) return "（打码触发）";
		if (addr == A_ScanTrig) return "（读码触发）";
		if (addr == A_UploadTrig) return "（上传触发）";
		if (addr == A_PinHeightTrig) return "（针高数据采集触发）";
		if (addr == A_PinHeightRes) return "（针高数据采集完成）";
		if (addr == A_PlcContent) return "（PLC 附带内容）";
		return "";
	}

	private static byte[] Exception(byte fc, byte code)
	{
		var r = new byte[9];
		r[7] = (byte)(fc + 0x80);
		r[8] = code;
		return r;
	}

	private static bool ReadExactly(NetworkStream s, byte[] buf, int offset, int count)
	{
		var read = 0;
		while (read < count)
		{
			var n = s.Read(buf, offset + read, count - read);
			if (n == 0) return false;
			read += n;
		}
		return true;
	}

	// ============================================================
	// 寄存器写入辅助
	// ============================================================

	private static void WriteU16(int addr, ushort v) => Regs[addr] = v;

	/// <summary>写 DINT（32 位有符号整数，高字在前 —— Modbus 大端标准）。</summary>
	private static void WriteInt32HiLo(int addr, int value)
	{
		Regs[addr] = (ushort)((value >> 16) & 0xFFFF);
		Regs[addr + 1] = (ushort)(value & 0xFFFF);
	}

	/// <summary>写 DINT，字序 CDAB（寄存器 0 = 低字，与汇川 AM / 上位机默认口径一致）。</summary>
	private static void WriteInt32LoHi(int addr, int value)
	{
		Regs[addr] = (ushort)(value & 0xFFFF);
		Regs[addr + 1] = (ushort)((value >> 16) & 0xFFFF);
	}

	/// <summary>写单精度浮点，字序 CDAB（寄存器 0 = 低字 C,D；寄存器 1 = 高字 A,B）。
	/// 与上位机 Tha26003 默认口径 FloatCdab 严格对称，不能写成 ABCD。</summary>
	private static void WriteFloatCdab(int addr, float v)
	{
		var b = BitConverter.GetBytes(v);              // 小端 [D,C,B,A]
		Regs[addr] = (ushort)((b[1] << 8) | b[0]);     // C D（低字）
		Regs[addr + 1] = (ushort)((b[3] << 8) | b[2]); // A B（高字）
	}

	/// <summary>读 WORD 区 ASCII（高字节在前，与上位机 ParseAscii(swap=false) 对称）。</summary>
	/// <summary>把 ASCII 字符串写进 WORD 区（高字节在前，与上位机 ParseAscii 对称）。</summary>
	private static void WriteAscii(int addr, string text, int words)
	{
		for (int w = 0; w < words; w++)
		{
			var i = w * 2;
			int c1 = i < text.Length ? text[i] : 0;
			int c2 = i + 1 < text.Length ? text[i + 1] : 0;
			Regs[addr + w] = (ushort)((c1 << 8) | (c2 & 0xFF));
		}
	}

	/// <summary>WORD 区整段拷贝（模拟 PLC 内部数据搬运）。</summary>
	private static void CopyWordArea(int src, int dst, int words)
	{
		for (int i = 0; i < words; i++)
			Regs[dst + i] = Regs[src + i];
	}

	private static string ReadAscii(int addr, int words)
	{
		var sb = new StringBuilder(words * 2);
		for (int w = 0; w < words; w++)
		{
			var v = Regs[addr + w];
			var hi = (byte)(v >> 8);
			var lo = (byte)(v & 0xFF);
			if (hi == 0) break;
			if (hi >= 0x20 && hi <= 0x7E) sb.Append((char)hi);
			if (lo == 0) break;
			if (lo >= 0x20 && lo <= 0x7E) sb.Append((char)lo);
		}
		return sb.ToString();
	}
}
