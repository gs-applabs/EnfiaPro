namespace EnfiaPro.Models;

// Πεδία του εντύπου Ε9 (Α.1035/2023, ΦΕΚ Β΄1831). Οι κωδικοί βρίσκονται στο Services/E9Codes.cs.
public partial class PropertyItem
{
    string _Atak = ""; public string Atak { get => _Atak; set => Set(ref _Atak, value ?? ""); }
    string _Kaek = ""; public string Kaek { get => _Kaek; set => Set(ref _Kaek, value ?? ""); }
    string _Street = ""; public string Street { get => _Street; set => Set(ref _Street, value ?? ""); }
    string _PostalCode = ""; public string PostalCode { get => _PostalCode; set => Set(ref _PostalCode, value ?? ""); }
    string _Street2 = ""; public string Street2 { get => _Street2; set => Set(ref _Street2, value ?? ""); }
    string _Street3 = ""; public string Street3 { get => _Street3; set => Set(ref _Street3, value ?? ""); }
    string _Street4 = ""; public string Street4 { get => _Street4; set => Set(ref _Street4, value ?? ""); }
    string _BlockNumber = ""; public string BlockNumber { get => _BlockNumber; set => Set(ref _BlockNumber, value ?? ""); }
    string _ApaaCode = ""; public string ApaaCode { get => _ApaaCode; set => Set(ref _ApaaCode, value ?? ""); }
    string _CategoryCode = ""; public string CategoryCode { get => _CategoryCode; set => Set(ref _CategoryCode, value ?? ""); }
    string _SpecialConditionCode = ""; public string SpecialConditionCode { get => _SpecialConditionCode; set => Set(ref _SpecialConditionCode, value ?? ""); }
    string _FloorCode = ""; public string FloorCode { get => _FloorCode; set => Set(ref _FloorCode, value ?? ""); }
    string _RightCode = ""; public string RightCode { get => _RightCode; set => Set(ref _RightCode, value ?? ""); }
    string _UsufructYear = ""; public string UsufructYear { get => _UsufructYear; set => Set(ref _UsufructYear, value ?? ""); }
    string _UsufructAfm = ""; public string UsufructAfm { get => _UsufructAfm; set => Set(ref _UsufructAfm, value ?? ""); }
    string _PowerSupplyNo = ""; public string PowerSupplyNo { get => _PowerSupplyNo; set => Set(ref _PowerSupplyNo, value ?? ""); }
    string _SpecialCategoryCode = ""; public string SpecialCategoryCode { get => _SpecialCategoryCode; set => Set(ref _SpecialCategoryCode, value ?? ""); }
    string _UseCode = ""; public string UseCode { get => _UseCode; set => Set(ref _UseCode, value ?? ""); }
    string _ChangeCode = ""; public string ChangeCode { get => _ChangeCode; set => Set(ref _ChangeCode, value ?? ""); }
    string _FieldRoadCode = ""; public string FieldRoadCode { get => _FieldRoadCode; set => Set(ref _FieldRoadCode, value ?? ""); }
    // Only mixed-category archived E9 rows use this seven-column (10–16)
    // representation. Legacy single-category properties keep Area/FieldAreaType.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public decimal[]? E9FieldAreas { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasMixedE9FieldAreas => E9FieldAreas is not null;
    [System.Text.Json.Serialization.JsonIgnore]
    public string E9FieldAreasSummary => E9FieldAreas is { Length: 7 } areas
        ? string.Join(" · ", areas.Select((area, i) => (area, i)).Where(x => x.area > 0)
            .Select(x => $"({x.i + 10}) {x.area.ToString("0.00##########################", System.Globalization.CultureInfo.GetCultureInfo("el-GR"))}"))
        : "";
    string _FieldAreaType = ""; public string FieldAreaType { get => _FieldAreaType; set => Set(ref _FieldAreaType, value ?? ""); }
    string _FieldSpecialUse = ""; public string FieldSpecialUse { get => _FieldSpecialUse; set => Set(ref _FieldSpecialUse, value ?? ""); }
    string _FieldSpecialCategory = ""; public string FieldSpecialCategory { get => _FieldSpecialCategory; set => Set(ref _FieldSpecialCategory, value ?? ""); }
    string _FieldUseCode = ""; public string FieldUseCode { get => _FieldUseCode; set => Set(ref _FieldUseCode, value ?? ""); }
    double _FrontLength; public double FrontLength { get => _FrontLength; set => Set(ref _FrontLength, value); }
    double _FieldSeaDistance; public double FieldSeaDistance { get => _FieldSeaDistance; set => Set(ref _FieldSeaDistance, value); }
    double _FieldBuildingsArea; public double FieldBuildingsArea { get => _FieldBuildingsArea; set => Set(ref _FieldBuildingsArea, value); }
    bool _Electrified; public bool Electrified { get => _Electrified; set => Set(ref _Electrified, value); }
    bool _FieldExpropriated; public bool FieldExpropriated { get => _FieldExpropriated; set => Set(ref _FieldExpropriated, value); }
    bool _FieldIrrigated; public bool FieldIrrigated { get => _FieldIrrigated; set => Set(ref _FieldIrrigated, value); }
}
