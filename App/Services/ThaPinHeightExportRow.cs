using AppZC.Models.DB;

namespace AppZC.Services;

/// <summary>
/// 针高数据导出/报表统一行模型（列头、列宽由 MiniExcel 特性控制）。
/// 统计页「针高数据」视图的手工导出（DateVM）使用本类型。
///
/// 列头口径与主页针高数据表一致：现场编号 Pin1~7、空白 Pin8、Pin9~16。
/// 注意属性名沿用采集字段序号（上针高8 绑定的是现场 Pin9 的数据），编号 8 为无数据空列。
/// 未采集值一律导出空串，不把 null 伪装成 0.000。
/// </summary>
public sealed class ThaPinHeightExportRow
{
	/// <summary>采集时间（= 针高数据记录落库时刻，报表第一列）。</summary>
	[MiniExcelLibs.Attributes.ExcelColumnName("采集时间")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(20)]
	public string 采集时间 { get; set; } = "";

	// ===== 上针高：Pin1~7、空白 Pin8、Pin9~16 =====

	[MiniExcelLibs.Attributes.ExcelColumnName("上针高1")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 上针高1 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("上针高2")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 上针高2 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("上针高3")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 上针高3 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("上针高4")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 上针高4 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("上针高5")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 上针高5 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("上针高6")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 上针高6 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("上针高7")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 上针高7 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("上针高8")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 上针高8空列 { get; set; } = ""; // 现场编号8空列，无数据
	[MiniExcelLibs.Attributes.ExcelColumnName("上针高9")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 上针高8 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("上针高10")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 上针高9 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("上针高11")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 上针高10 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("上针高12")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 上针高11 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("上针高13")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 上针高12 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("上针高14")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 上针高13 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("上针高15")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 上针高14 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("上针高16")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 上针高15 { get; set; } = "";

	// ===== 下针高：Pin1~7、空白 Pin8、Pin9~16 =====

	[MiniExcelLibs.Attributes.ExcelColumnName("下针高1")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 下针高1 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("下针高2")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 下针高2 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("下针高3")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 下针高3 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("下针高4")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 下针高4 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("下针高5")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 下针高5 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("下针高6")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 下针高6 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("下针高7")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 下针高7 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("下针高8")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 下针高8空列 { get; set; } = ""; // 现场编号8空列，无数据
	[MiniExcelLibs.Attributes.ExcelColumnName("下针高9")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 下针高8 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("下针高10")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 下针高9 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("下针高11")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 下针高10 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("下针高12")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 下针高11 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("下针高13")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 下针高12 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("下针高14")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 下针高13 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("下针高15")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 下针高14 { get; set; } = "";
	[MiniExcelLibs.Attributes.ExcelColumnName("下针高16")]
	[MiniExcelLibs.Attributes.ExcelColumnWidth(12)]
	public string 下针高15 { get; set; } = "";

	/// <summary>针高数据记录 → 导出/报表行（唯一映射入口）。</summary>
	public static ThaPinHeightExportRow From(ThaPinHeightRecord r) => new()
	{
		采集时间 = r.CreateTime.ToString("yyyy-MM-dd HH:mm:ss"),
		上针高1 = F(r.TopPinHeight1),
		上针高2 = F(r.TopPinHeight2),
		上针高3 = F(r.TopPinHeight3),
		上针高4 = F(r.TopPinHeight4),
		上针高5 = F(r.TopPinHeight5),
		上针高6 = F(r.TopPinHeight6),
		上针高7 = F(r.TopPinHeight7),
		上针高8空列 = "",
		上针高8 = F(r.TopPinHeight8),
		上针高9 = F(r.TopPinHeight9),
		上针高10 = F(r.TopPinHeight10),
		上针高11 = F(r.TopPinHeight11),
		上针高12 = F(r.TopPinHeight12),
		上针高13 = F(r.TopPinHeight13),
		上针高14 = F(r.TopPinHeight14),
		上针高15 = F(r.TopPinHeight15),
		下针高1 = F(r.BottomPinHeight1),
		下针高2 = F(r.BottomPinHeight2),
		下针高3 = F(r.BottomPinHeight3),
		下针高4 = F(r.BottomPinHeight4),
		下针高5 = F(r.BottomPinHeight5),
		下针高6 = F(r.BottomPinHeight6),
		下针高7 = F(r.BottomPinHeight7),
		下针高8空列 = "",
		下针高8 = F(r.BottomPinHeight8),
		下针高9 = F(r.BottomPinHeight9),
		下针高10 = F(r.BottomPinHeight10),
		下针高11 = F(r.BottomPinHeight11),
		下针高12 = F(r.BottomPinHeight12),
		下针高13 = F(r.BottomPinHeight13),
		下针高14 = F(r.BottomPinHeight14),
		下针高15 = F(r.BottomPinHeight15),
	};

	/// <summary>数值显示：null（未采集）导出空串，不伪装成 0.000。</summary>
	private static string F(double? v) => v?.ToString("F3") ?? "";
}
