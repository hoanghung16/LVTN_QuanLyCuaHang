using System.ComponentModel;

namespace LVTN_HoangHung.Items;
// Dữ liệu danh mục dùng để hiển thị và chỉnh sửa trên giao diện.
public sealed class CategoryItem : INotifyPropertyChanged
{
    public string Code { get; }

    private string _name = "";
    public string Name
    {
        get => _name;
        set
        {
            value ??= "";
            if (_name == value)
                return;
            _name = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
        }
    }

    private string _description = "";
    public string Description
    {
        get => _description;
        set
        {
            value ??= "";
            if (_description == value)
                return;
            _description = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Description)));
        }
    }

    public int ProductCount { get; }
    public int StockCount { get; }

    private string _status;
    public string Status
    {
        get => _status;
        set
        {
            if (_status == value)
                return;
            _status = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Status)));
        }
    }

    public string ProductSummary => $"{ProductCount} sản phẩm";

    public event PropertyChangedEventHandler? PropertyChanged;
    public CategoryItem(string code, string name, string description, int productCount, int stockCount, string status)
    {
        Code = code;
        Name = name;
        Description = description;
        ProductCount = productCount;
        StockCount = stockCount;
        _status = status;
    }
}
