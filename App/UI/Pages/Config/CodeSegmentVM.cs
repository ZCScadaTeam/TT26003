using AppZC.Services;
using ZC.Mvvm;

namespace AppZC.UI.Pages;

/// <summary>
/// 产品码分段编辑行（配置页「码规则 → 产品码分段」DataGrid 的一行）。
/// 段名 / 取值方式 / 取值或时间格式 / 定长，按顺序拼成打码内容。
/// </summary>
[ObservableObject]
public partial class CodeSegmentVM
{
	public partial string Name { get; set; } = "";

	/// <summary>下拉显示项（Fixed（固定值）/ Time（时间格式）/ Serial（产品批次号））。</summary>
	public partial string ModeDisplay { get; set; } = CodeSegmentModes.AllWithHint[0];

	/// <summary>Fixed=固定值；Time=时间格式（如 HHmmss / yy / dd）。</summary>
	public partial string Value { get; set; } = "";

	/// <summary>定长（不足左补 0，超长保留低位）。</summary>
	public partial string Length { get; set; } = "1";

	/// <summary>穴号段：值由打码触发读取 PLC %MW10800，配置页锁定，不能改值/方式/段名/定长。</summary>
	public partial bool IsCavity { get; set; }

	/// <summary>取值方式下拉项。</summary>
	public string[] ModeOptions { get; } = CodeSegmentModes.InputWithHint;

	/// <summary>任一项变更时通知宿主刷新"总长/示例"。</summary>
	public event Action? Changed;

	partial void OnNameChanged(string value)
	{
		RefreshCavityFlag();
		Changed?.Invoke();
	}

	partial void OnModeDisplayChanged(string value)
	{
		RefreshCavityFlag();
		Changed?.Invoke();
	}

	partial void OnValueChanged(string value) => Changed?.Invoke();
	partial void OnLengthChanged(string value) => Changed?.Invoke();

	private void RefreshCavityFlag()
	{
		var isCavity = ThaCodeAssembly.IsCavitySegment(Name, ModeDisplay);
		if (IsCavity != isCavity)
			IsCavity = isCavity;
		// 穴号只认本次触发从 PLC 读到的值，不在内存/配置文件里保留手填旧值。
		if (isCavity && !string.IsNullOrEmpty(Value))
			Value = "";
	}

	/// <summary>转成配置模型（长度非法按 0 处理 = 该段跳过）。</summary>
	public CodeSegment ToModel()
	{
		var isCavity = IsCavity || ThaCodeAssembly.IsCavitySegment(Name, ModeDisplay);
		return new CodeSegment
		{
			Name = Name?.Trim() ?? "",
			Mode = isCavity ? CodeSegmentModes.Cavity : CodeSegmentModes.Parse(ModeDisplay),
			Value = isCavity ? "" : Value ?? "",
			Length = int.TryParse(Length?.Trim(), out var n) && n > 0 ? n : 0,
		};
	}

	public static CodeSegmentVM From(CodeSegment seg)
	{
		var isCavity = ThaCodeAssembly.IsCavitySegment(seg);
		return new CodeSegmentVM
		{
			Name = seg.Name,
			ModeDisplay = CodeSegmentModes.ToDisplay(isCavity ? CodeSegmentModes.Cavity : seg.Mode),
			Value = isCavity ? "" : seg.Value,
			Length = seg.Length.ToString(),
		};
	}
}
