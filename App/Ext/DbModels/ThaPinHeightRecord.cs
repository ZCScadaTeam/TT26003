using SqlSugar;

namespace AppZC.Models.DB;

/// <summary>
/// THA26003 针高数据采集记录（SQLite 本地库 ThaPinHeightRecord 表）。
/// 独立采集通道：PLC 置 %MW10704=1 触发 → 上位机只读上/下针高共 30 点 → 落本表一条记录
/// → 完成后复位 %MW10704=0，再写 %MW10706=1。
///
/// 只含针高：上针高 Pin1~15（%MW10022~10051）+ 下针高 Pin1~15（%MW10122~10151）；
/// 不含位置度、结果字、码等其它产品数据（那部分仍走 %MW10700 上传站 → ThaProductRecord）。
/// 数值口径同 ThaProductRecord：DINT ÷1000，字序由 PinHeightFormat 配置决定。
/// **未采集的字段存 NULL**（界面显示 `--`，不伪装成 0.000）。
/// </summary>
[SugarTable("ThaPinHeightRecord", TableDescription = "THA26003 针高数据采集记录")]
[SugarIndex("idx_tha_pinheight_create_time", nameof(CreateTime), OrderByType.Asc, false)]
public class ThaPinHeightRecord
{
	/// <summary>雪花主键（SnowFlakeSingle.Instance.NextId()）。</summary>
	[SugarColumn(IsPrimaryKey = true)]
	public long Id { get; set; }

	/// <summary>采集时间（= 针高数据采集落库时间）。</summary>
	[SugarColumn(ColumnDescription = "采集时间")]
	public DateTime CreateTime { get; set; }

	// ===== 上针高 Pin1~15（%MW10022~10051，2WORD 步进；未采集为 null）=====

	[SugarColumn(ColumnDescription = "上针高 Pin1", IsNullable = true)]  public double? TopPinHeight1  { get; set; }
	[SugarColumn(ColumnDescription = "上针高 Pin2", IsNullable = true)]  public double? TopPinHeight2  { get; set; }
	[SugarColumn(ColumnDescription = "上针高 Pin3", IsNullable = true)]  public double? TopPinHeight3  { get; set; }
	[SugarColumn(ColumnDescription = "上针高 Pin4", IsNullable = true)]  public double? TopPinHeight4  { get; set; }
	[SugarColumn(ColumnDescription = "上针高 Pin5", IsNullable = true)]  public double? TopPinHeight5  { get; set; }
	[SugarColumn(ColumnDescription = "上针高 Pin6", IsNullable = true)]  public double? TopPinHeight6  { get; set; }
	[SugarColumn(ColumnDescription = "上针高 Pin7", IsNullable = true)]  public double? TopPinHeight7  { get; set; }
	[SugarColumn(ColumnDescription = "上针高 Pin8", IsNullable = true)]  public double? TopPinHeight8  { get; set; }
	[SugarColumn(ColumnDescription = "上针高 Pin9", IsNullable = true)]  public double? TopPinHeight9  { get; set; }
	[SugarColumn(ColumnDescription = "上针高 Pin10", IsNullable = true)] public double? TopPinHeight10 { get; set; }
	[SugarColumn(ColumnDescription = "上针高 Pin11", IsNullable = true)] public double? TopPinHeight11 { get; set; }
	[SugarColumn(ColumnDescription = "上针高 Pin12", IsNullable = true)] public double? TopPinHeight12 { get; set; }
	[SugarColumn(ColumnDescription = "上针高 Pin13", IsNullable = true)] public double? TopPinHeight13 { get; set; }
	[SugarColumn(ColumnDescription = "上针高 Pin14", IsNullable = true)] public double? TopPinHeight14 { get; set; }
	[SugarColumn(ColumnDescription = "上针高 Pin15", IsNullable = true)] public double? TopPinHeight15 { get; set; }

	// ===== 下针高 Pin1~15（%MW10122~10151）=====

	[SugarColumn(ColumnDescription = "下针高 Pin1", IsNullable = true)]  public double? BottomPinHeight1  { get; set; }
	[SugarColumn(ColumnDescription = "下针高 Pin2", IsNullable = true)]  public double? BottomPinHeight2  { get; set; }
	[SugarColumn(ColumnDescription = "下针高 Pin3", IsNullable = true)]  public double? BottomPinHeight3  { get; set; }
	[SugarColumn(ColumnDescription = "下针高 Pin4", IsNullable = true)]  public double? BottomPinHeight4  { get; set; }
	[SugarColumn(ColumnDescription = "下针高 Pin5", IsNullable = true)]  public double? BottomPinHeight5  { get; set; }
	[SugarColumn(ColumnDescription = "下针高 Pin6", IsNullable = true)]  public double? BottomPinHeight6  { get; set; }
	[SugarColumn(ColumnDescription = "下针高 Pin7", IsNullable = true)]  public double? BottomPinHeight7  { get; set; }
	[SugarColumn(ColumnDescription = "下针高 Pin8", IsNullable = true)]  public double? BottomPinHeight8  { get; set; }
	[SugarColumn(ColumnDescription = "下针高 Pin9", IsNullable = true)]  public double? BottomPinHeight9  { get; set; }
	[SugarColumn(ColumnDescription = "下针高 Pin10", IsNullable = true)] public double? BottomPinHeight10 { get; set; }
	[SugarColumn(ColumnDescription = "下针高 Pin11", IsNullable = true)] public double? BottomPinHeight11 { get; set; }
	[SugarColumn(ColumnDescription = "下针高 Pin12", IsNullable = true)] public double? BottomPinHeight12 { get; set; }
	[SugarColumn(ColumnDescription = "下针高 Pin13", IsNullable = true)] public double? BottomPinHeight13 { get; set; }
	[SugarColumn(ColumnDescription = "下针高 Pin14", IsNullable = true)] public double? BottomPinHeight14 { get; set; }
	[SugarColumn(ColumnDescription = "下针高 Pin15", IsNullable = true)] public double? BottomPinHeight15 { get; set; }
}
