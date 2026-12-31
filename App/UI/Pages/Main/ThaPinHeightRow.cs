using AppZC.Models.DB;
using ZC.Mvvm;

namespace AppZC.UI.Pages;

/// <summary>
/// THA26003 针高数据采集行（主页「针高数据」表格用）。
/// 只含采集时间 + 上/下针高各 15 点（Pin1~7、空白 Pin8、Pin9~16 的列头口径同产品记录表）。
/// **未采集的字段一律显示 `--`**（源数据为 NULL，不伪装成 0.000）。
/// </summary>
[ObservableObject]
public partial class ThaPinHeightRow
{
	/// <summary>针高数据记录主键（不显示）。</summary>
	public long RecordId { get; set; }

	/// <summary>采集时间。</summary>
	public partial string Time { get; set; } = "--";

	/// <summary>上针高 Pin1(mm)。</summary>
	public partial string Top1 { get; set; } = "--";
	/// <summary>上针高 Pin2(mm)。</summary>
	public partial string Top2 { get; set; } = "--";
	/// <summary>上针高 Pin3(mm)。</summary>
	public partial string Top3 { get; set; } = "--";
	/// <summary>上针高 Pin4(mm)。</summary>
	public partial string Top4 { get; set; } = "--";
	/// <summary>上针高 Pin5(mm)。</summary>
	public partial string Top5 { get; set; } = "--";
	/// <summary>上针高 Pin6(mm)。</summary>
	public partial string Top6 { get; set; } = "--";
	/// <summary>上针高 Pin7(mm)。</summary>
	public partial string Top7 { get; set; } = "--";
	/// <summary>上针高 Pin8(mm)。</summary>
	public partial string Top8 { get; set; } = "--";
	/// <summary>上针高 Pin9(mm)。</summary>
	public partial string Top9 { get; set; } = "--";
	/// <summary>上针高 Pin10(mm)。</summary>
	public partial string Top10 { get; set; } = "--";
	/// <summary>上针高 Pin11(mm)。</summary>
	public partial string Top11 { get; set; } = "--";
	/// <summary>上针高 Pin12(mm)。</summary>
	public partial string Top12 { get; set; } = "--";
	/// <summary>上针高 Pin13(mm)。</summary>
	public partial string Top13 { get; set; } = "--";
	/// <summary>上针高 Pin14(mm)。</summary>
	public partial string Top14 { get; set; } = "--";
	/// <summary>上针高 Pin15(mm)。</summary>
	public partial string Top15 { get; set; } = "--";

	/// <summary>下针高 Pin1(mm)。</summary>
	public partial string Bottom1 { get; set; } = "--";
	/// <summary>下针高 Pin2(mm)。</summary>
	public partial string Bottom2 { get; set; } = "--";
	/// <summary>下针高 Pin3(mm)。</summary>
	public partial string Bottom3 { get; set; } = "--";
	/// <summary>下针高 Pin4(mm)。</summary>
	public partial string Bottom4 { get; set; } = "--";
	/// <summary>下针高 Pin5(mm)。</summary>
	public partial string Bottom5 { get; set; } = "--";
	/// <summary>下针高 Pin6(mm)。</summary>
	public partial string Bottom6 { get; set; } = "--";
	/// <summary>下针高 Pin7(mm)。</summary>
	public partial string Bottom7 { get; set; } = "--";
	/// <summary>下针高 Pin8(mm)。</summary>
	public partial string Bottom8 { get; set; } = "--";
	/// <summary>下针高 Pin9(mm)。</summary>
	public partial string Bottom9 { get; set; } = "--";
	/// <summary>下针高 Pin10(mm)。</summary>
	public partial string Bottom10 { get; set; } = "--";
	/// <summary>下针高 Pin11(mm)。</summary>
	public partial string Bottom11 { get; set; } = "--";
	/// <summary>下针高 Pin12(mm)。</summary>
	public partial string Bottom12 { get; set; } = "--";
	/// <summary>下针高 Pin13(mm)。</summary>
	public partial string Bottom13 { get; set; } = "--";
	/// <summary>下针高 Pin14(mm)。</summary>
	public partial string Bottom14 { get; set; } = "--";
	/// <summary>下针高 Pin15(mm)。</summary>
	public partial string Bottom15 { get; set; } = "--";

	/// <summary>从数据库记录构建行。</summary>
	public static ThaPinHeightRow From(ThaPinHeightRecord r)
	{
		var row = new ThaPinHeightRow
		{
			RecordId = r.Id,
			Time = r.CreateTime.ToString("yyyy-MM-dd HH:mm:ss"),
			Top1 = F(r.TopPinHeight1), Top2 = F(r.TopPinHeight2), Top3 = F(r.TopPinHeight3),
			Top4 = F(r.TopPinHeight4), Top5 = F(r.TopPinHeight5), Top6 = F(r.TopPinHeight6),
			Top7 = F(r.TopPinHeight7), Top8 = F(r.TopPinHeight8), Top9 = F(r.TopPinHeight9),
			Top10 = F(r.TopPinHeight10), Top11 = F(r.TopPinHeight11), Top12 = F(r.TopPinHeight12),
			Top13 = F(r.TopPinHeight13), Top14 = F(r.TopPinHeight14), Top15 = F(r.TopPinHeight15),
			Bottom1 = F(r.BottomPinHeight1), Bottom2 = F(r.BottomPinHeight2), Bottom3 = F(r.BottomPinHeight3),
			Bottom4 = F(r.BottomPinHeight4), Bottom5 = F(r.BottomPinHeight5), Bottom6 = F(r.BottomPinHeight6),
			Bottom7 = F(r.BottomPinHeight7), Bottom8 = F(r.BottomPinHeight8), Bottom9 = F(r.BottomPinHeight9),
			Bottom10 = F(r.BottomPinHeight10), Bottom11 = F(r.BottomPinHeight11), Bottom12 = F(r.BottomPinHeight12),
			Bottom13 = F(r.BottomPinHeight13), Bottom14 = F(r.BottomPinHeight14), Bottom15 = F(r.BottomPinHeight15),
		};
		return row;
	}

	/// <summary>数值显示：null（未采集）一律 `--`，不伪装成 0.000。</summary>
	private static string F(double? v) => v?.ToString("F3") ?? "--";
}
