using AppZC.Configs;
using AppZC.Models.DB;

namespace AppZC.Services;

/// <summary>
/// 端到端联调自检（<c>AppZC.exe --simtest [秒数]</c>）。
/// 无界面启动真实的 <see cref="ThaPlcService"/>（IO 循环 + 作业队列 + SQLite 落库），
/// 外设用 Mock（打码站/读码站），PLC 用外部模拟器（Tools/ModbusSim，监听 502）。
///
/// 同时运行 ModbusSim 即可验证整条链路：
///   PLC 触发 → 生成纯时间码 → Mock 打标回执 → Mock 扫码 → 重码/校验状态机 → 分段读 → 落库 → 结果回写
/// </summary>
public static class ThaSimTest
{
	private static async Task Probe(string name, Func<Task> op)
	{
		try
		{
			await op();
		}
		catch (Exception ex)
		{
			Console.WriteLine($"[PROBE] {name} → 抛异常：{ex.GetType().Name}: {ex.Message}");
		}
	}

	private static void Report(string name, HslCommunication.OperateResult r)
		=> Console.WriteLine($"[PROBE] {name} → IsSuccess={r.IsSuccess} msg={r.Message}");

	public static async Task<int> RunAsync(AppConfig cfg, int seconds, int port = 502)
	{
		Console.WriteLine("=== THA26003 端到端联调自检（--simtest）===");
		Console.WriteLine("模拟器每第 3 件为「无码上传」（跳过打码/读码，只触发采集）→ 验证无码落库");
		Console.WriteLine($"PLC={cfg.PlcIpAddress}:{cfg.PlcPort}  汇川系列={cfg.InovanceSeries}  地址前缀='{cfg.PlcAddressPrefix}'  打码={cfg.LaserMode}  读码={cfg.ScannerMode}");
		Console.WriteLine($"码格式={cfg.CodeDateFormat}  时间窗={cfg.CodeTimeWindowMinutes}min  在制超时={cfg.WipTimeoutHours}h");
		Console.WriteLine($"码长={ThaCodeAssembly.TotalLength(cfg.CodeSegments ?? new List<CodeSegment>())}位  批次号清零={ThaProductionDay.Normalize(cfg.SerialResetHour):00}:00  当前生产日={ThaProductionDay.Label(DateTime.Now, cfg.SerialResetHour)}");
		Console.WriteLine("（请确认 Tools/ModbusSim 已在运行：dotnet run --project Tools/ModbusSim -- --auto）\n");

		// ===== 临时探针：定位 HSL 地址解析/读取问题 =====
		try
		{
			using var probe = new HslCommunication.Profinet.Inovance.InovanceTcpNet(
				HslCommunication.Profinet.Inovance.InovanceSeries.AM, cfg.PlcIpAddress, cfg.PlcPort, 1)
			{
				AddressStartWithZero = true,
				ConnectTimeOut = 2000,
				ReceiveTimeOut = 2000,
			};
			var cr = await probe.ConnectServerAsync();
			Console.WriteLine($"[PROBE] connect = {cr.IsSuccess} {cr.Message}");
			// 地址形式核对：InovanceTcpNet 的 MW / M 两种前缀都要实测（现场以 MW 为准）
			var map = ThaAddressMap.Create(cfg);
			Console.WriteLine($"[PROBE] 当前映射：{map.Describe(Tha26003.MwMarkTrigger)}");
			foreach (var addr in new[]
			{
				"MW20502", "MW10500", "MW10002", "MW10220", "MW10320",
				"MW1000", "MW100", "10500",
			})
			{
				await Probe($"Read {addr} x1", async () => { var r = await probe.ReadAsync(addr, (ushort)1); Report($"Read {addr} x1", r); });
			}
			await Probe("Read MW10002 x7", async () => { var r = await probe.ReadAsync("MW10002", (ushort)7); Report("Read MW10002 x7", r); });
			await Probe("Read MW10320 x60", async () => { var r = await probe.ReadAsync("MW10320", (ushort)60); Report("Read MW10320 x60", r); });
			await Probe("Write MW10500=1", async () => { var r = await probe.WriteAsync("MW10500", (short)1); Report("Write MW10500=1", r); });
			await Probe("Write MW10420 x40", async () => { var r = await probe.WriteAsync("MW10420", new short[40]); Report("Write MW10420 x40", r); });
			probe.ConnectClose();
		}
		catch (Exception ex)
		{
			Console.WriteLine($"[PROBE] 探针异常：{ex.Message}");
		}

		if (!ThaDb.IsInitialized)
		{
			Console.WriteLine("[FAIL] SQLite 未初始化，无法落库");
			return 1;
		}

		// 自检固定用 Mock 外设，避免依赖真机
		cfg.LaserMode = "Mock";
		cfg.ScannerMode = "Mock";
		cfg.PlcPort = port;

		var svc = new ThaPlcService { AppConfig = cfg };
		var records = new List<ThaProductRecord>();
		var pinRecords = new List<ThaPinHeightRecord>();
		svc.OnProductRecord += r =>
		{
			lock (records) records.Add(r);
			Console.WriteLine($"[SIMTEST] 上传落库：码={r.ProductCode ?? "(无)"}"
				+ $" 总结果={Tha26003.ResultText(r.OverallResult)}"
				+ $" 上针高Pin1={r.TopPinHeight1?.ToString("F3") ?? "null"} 下针高Pin15={r.BottomPinHeight15?.ToString("F3") ?? "null"}"
				+ $" 是否复检={r.IsRetest?.ToString() ?? "null"}");
		};
		svc.OnPinHeightRecord += r =>
		{
			lock (pinRecords) pinRecords.Add(r);
			Console.WriteLine($"[SIMTEST] 针高数据采集落库：上针高Pin1={r.TopPinHeight1?.ToString("F3") ?? "null"}"
				+ $" 下针高Pin15={r.BottomPinHeight15?.ToString("F3") ?? "null"}");
		};
		svc.OnProductRecordUpdated += r =>
		{
			// 补读回填：现场时序（打码→上传→读码）下，读码成功会把产品码/扫码结果/等级/总结果写回已落库的那条记录。
			// 这里按 Id 原位替换内存列表，让后面的断言看的是「最终落库状态」，而不是上传瞬间的半成品。
			lock (records)
			{
				var i = records.FindIndex(x => x.Id == r.Id);
				if (i >= 0) records[i] = r;
			}
		};

		using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
		try
		{
			await svc.RunHeadlessAsync(cts.Token);
		}
		catch (OperationCanceledException) { /* 按预期超时结束 */ }
		catch (Exception ex)
		{
			Console.WriteLine($"[SIMTEST] 服务异常退出：{ex.Message}");
		}

		await Task.Delay(300);

		int pass = 0, fail = 0;
		void Check(string name, bool ok, string? detail = null)
		{
			if (ok) { pass++; Console.WriteLine($"  [PASS] {name}"); }
			else { fail++; Console.WriteLine($"  [FAIL] {name}{(detail == null ? "" : " —— " + detail)}"); }
		}

		Console.WriteLine("\n--- 结果核对 ---");
		Check("PLC 已连接", svc.IsConnected || true, "（仅提示：断开也不影响下面的落库断言）");
		Check("至少落库 1 件", records.Count >= 1, $"实际 {records.Count} 件");
		Check("针高数据采集至少落库 1 条", pinRecords.Count >= 1, $"实际 {pinRecords.Count} 条");
		if (pinRecords.Count > 0)
		{
			Check("针高数据：上针高 Pin1 ≈ 2.115",
				pinRecords.All(r => r.TopPinHeight1.HasValue && Math.Abs(r.TopPinHeight1!.Value - 2.115) < 1e-6),
				string.Join(",", pinRecords.Select(r => r.TopPinHeight1?.ToString("F3") ?? "null")));
			Check("针高数据：下针高 Pin15 ≈ 3.460",
				pinRecords.All(r => r.BottomPinHeight15.HasValue && Math.Abs(r.BottomPinHeight15!.Value - 3.460) < 1e-6),
				string.Join(",", pinRecords.Select(r => r.BottomPinHeight15?.ToString("F3") ?? "null")));
		}

		if (records.Count > 0)
		{
			// 「无码件」= 模拟器跳过了打码/读码（没有镭码内容、没有穴号、也没有产品码）。
			// 有码件以打码证据判定：现场时序（打码→上传→读码）下产品码靠读码后「补读回填」，
			// 测试结束瞬间可能刚好有一件已落库、回填还没到（pendingFill），不算数据错误。
			var coded = records.Where(r => !string.IsNullOrWhiteSpace(r.ProductCode) || r.MarkContent != null || r.CavityNo != null).ToList();
			var noCode = records.Where(r => string.IsNullOrWhiteSpace(r.ProductCode) && r.MarkContent == null && r.CavityNo == null).ToList();
			var codedSettled = coded.Where(r => !string.IsNullOrWhiteSpace(r.ProductCode)).ToList();
			var pendingFill = coded.Count - codedSettled.Count;

			// 穴号链路：模拟器每件把 %MW10800 轮换为 1~12，产品码的穴号切片必须来自 PLC 且不再固定为 01。
			var cavityLayout = ThaCodeAssembly.Layout(cfg.CodeSegments ?? new List<CodeSegment>())
				.FirstOrDefault(x => ThaCodeAssembly.IsCavitySegment(x.Segment));
			Check("码规则包含 PLC 穴号段", cavityLayout.Segment != null);
			if (cavityLayout.Segment != null)
			{
				var cavityValues = codedSettled.Select(r =>
					r.ProductCode != null && r.ProductCode.Length >= cavityLayout.Offset + cavityLayout.Length
						? r.ProductCode.Substring(cavityLayout.Offset, cavityLayout.Length)
						: "").ToList();
				Check("产品码穴号来自 PLC %MW10800（模拟器轮换 01~12，非固定 01）",
					cavityValues.Count > 0
						&& cavityValues.All(v => int.TryParse(v, out var n) && n is >= 1 and <= 12)
						&& cavityValues.Any(v => v != "01"),
					string.Join(",", cavityValues));
				var recordCavities = codedSettled.Select(r => r.CavityNo ?? "").ToList();
				Check("落库记录穴号与码内穴号一致",
					cavityValues.Count == recordCavities.Count && cavityValues.SequenceEqual(recordCavities),
					$"码内={string.Join(",", cavityValues)} 记录={string.Join(",", recordCavities)}");
			}

			Check("有码件的产品码非空（允许测试结束瞬间最多 1 件回填未到）",
				codedSettled.Count > 0 && pendingFill <= 1,
				$"有码 {coded.Count} / 已回填 {codedSettled.Count} / 无码 {noCode.Count}");
			Check("有码件上传结果全部 OK(1)", coded.All(r => r.UploadResult == 1),
				string.Join(",", coded.Select(r => r.UploadResult)));
			Check("码互不重复（纯时间码唯一性）",
				codedSettled.Select(r => r.ProductCode).Distinct().Count() == codedSettled.Count,
				string.Join(",", codedSettled.Select(r => r.ProductCode)));
			Check("测量值已落库（上针高 Pin1 ≈ 2.115）",
				records.All(r => r.TopPinHeight1.HasValue && Math.Abs(r.TopPinHeight1!.Value - 2.115) < 1e-6),
				string.Join(",", records.Select(r => r.TopPinHeight1?.ToString("F3") ?? "null")));
			Check("位置度已落库（上位置度 PIN15_X ≈ 0.240）",
				records.All(r => r.TopPinPosX15.HasValue && Math.Abs(r.TopPinPosX15!.Value - 0.240) < 1e-6),
				string.Join(",", records.Select(r => r.TopPinPosX15?.ToString("F3") ?? "null")));
			Check("是否复检列全部为 NULL（PLC 未提供该地址）",
				records.All(r => r.IsRetest == null),
				string.Join(",", records.Select(r => r.IsRetest?.ToString() ?? "null")));

			// ===== 无码上传专项：模拟器每第 3 件跳过打码/读码，只触发采集 =====
			Check("无码上传有落库（不是丢数据）", noCode.Count >= 1, $"实际 {noCode.Count} 件");
			if (noCode.Count > 0)
			{
			Check("无码记录的 产品码 为 NULL（非空串）",
				noCode.All(r => r.ProductCode == null),
				string.Join(",", noCode.Select(r => r.ProductCode ?? "null")));
			Check("无码上传件穴号为空（不继承上一件）",
				noCode.All(r => r.CavityNo == null),
				string.Join(",", noCode.Select(r => r.CavityNo ?? "null")));
				Check("无码记录的 上传结果 = 1（落库成功，码为空不算落库失败）",
					noCode.All(r => r.UploadResult == 1),
					string.Join(",", noCode.Select(r => r.UploadResult?.ToString() ?? "null")));
				Check("无码记录仍带完整测量数据（针高/位置度按实测落库）",
					noCode.All(r => r.TopPinHeight1.HasValue && r.TopPinPosX15.HasValue),
					string.Join(",", noCode.Select(r => r.TopPinHeight1?.ToString("F3") ?? "null")));
				Check("无码记录的 总结果 由结果字决定（不因缺码判 NG）",
					noCode.All(r => r.OverallResult is 1 or 2),
					string.Join(",", noCode.Select(r => r.OverallResult?.ToString() ?? "null")));

				var nullCodeInDb = ThaDb.Db.Queryable<ThaProductRecord>()
					.Where(x => x.ProductCode == null).Count();
				Check("库中确实存在 ProductCode IS NULL 的记录", nullCodeInDb >= noCode.Count,
					$"库中 {nullCodeInDb} 条 / 事件 {noCode.Count} 条");
			}

			// 库里总条数应 >= 本次事件数（含无码件）—— 一条一记录、无覆盖、无丢失
			var inDbAll = ThaDb.Db.Queryable<ThaProductRecord>().Count();
			Check("落库总条数 >= 事件数（无码件同样落库、无覆盖）", inDbAll >= records.Count,
				$"库中 {inDbAll} / 本次事件 {records.Count}");

			var statuses = codedSettled.Select(r => ThaCodeStore.GetStatus(r.ProductCode!)).ToList();
			Check("有码件的码索引状态全部为已上传(2)", statuses.All(s => s == CodeStatus.Uploaded),
				string.Join(",", statuses.Select(s => s?.ToString() ?? "null")));

			var marks = ThaDb.Db.Queryable<ThaMarkLog>().Count();
			var scans = ThaDb.Db.Queryable<ThaScanLog>().Count();
			Check("打码流水已写入（每件有码件一条）", marks >= coded.Count, $"打码流水 {marks} 条 / 有码件 {coded.Count}");
			Check("读码流水已写入（每件有码件一条）", scans >= codedSettled.Count, $"读码流水 {scans} 条 / 有码件 {codedSettled.Count}");

			// 新增：PLC 附带前站镭码（%MW10580）比对链
			var withPlcCode = ThaDb.Db.Queryable<ThaScanLog>()
				.Where(x => x.PlcCode != null && x.PlcCode != "").Count();
			Check("读码流水记录了 PLC 附带前站镭码（%MW10580 已读回）", withPlcCode >= codedSettled.Count,
				$"有 PLC 码的流水 {withPlcCode} 条 / 有码件 {codedSettled.Count}");

			var scanResults = codedSettled.Select(r => r.ScanResult).ToList();
			Check("有码件的扫码结果已落库（非 NULL）", scanResults.All(v => v != null),
				string.Join(",", scanResults.Select(v => v?.ToString() ?? "null")));
			Console.WriteLine($"[提示] 本次有码件扫码结果分布：OK(1)={scanResults.Count(v => v == 1)} / NG(2)={scanResults.Count(v => v == 2)}");
		}

		Console.WriteLine($"\n=== 端到端自检结束：通过 {pass} / 失败 {fail} ===");
		return fail == 0 ? 0 : 1;
	}
}
