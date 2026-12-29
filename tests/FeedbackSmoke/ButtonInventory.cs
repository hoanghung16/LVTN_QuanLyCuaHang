using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Input;
using System.Xml;
using System.Xml.Linq;
using LVTN_HoangHung.ViewModels;

internal static class ButtonInventory
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";
    private static readonly Type[] Management = [
        typeof(BrandManagementViewModel), typeof(CategoryManagementViewModel), typeof(CustomerManagementViewModel),
        typeof(SupplierManagementViewModel), typeof(FinanceCompanyViewModel), typeof(PromotionManagementViewModel),
        typeof(WarrantyManagementViewModel)
    ];

    private static Type[] Owners(string file, string command) => Path.GetFileName(file) switch
    {
        "ManagementDialog.xaml" => Management,
        "DatabaseConnectionEditor.xaml" => [typeof(DatabaseSettingsViewModel)],
        "FinanceCompanyView.xaml" => [typeof(FinanceCompanyViewModel)],
        "SpecificationForm.xaml" => [typeof(SpecificationManagementViewModel)],
        "AddCustomerForm.xaml" => [typeof(CustomerManagementViewModel), typeof(SaleManagementViewModel)],
        "FeedbackDialog.xaml" when file.Contains("/Suppliers/") => [typeof(SupplierManagementViewModel), typeof(FinanceCompanyViewModel)],
        "SaleFeedbackDialog.xaml" when command is "BoKhoanThanhToanCommand" or "TachKhoanThanhToanCommand" => [typeof(SalePaymentForm)],
        _ => file.Split('/')[1] switch
        {
            "Brands" => [typeof(BrandManagementViewModel)],
            "Categories" => [typeof(CategoryManagementViewModel)],
            "Customers" => [typeof(CustomerManagementViewModel)],
            "Overview" => [typeof(DashboardViewModel)],
            "Products" => [typeof(ProductManagementViewModel)],
            "Promotions" => [typeof(PromotionManagementViewModel)],
            "Purchases" => [typeof(PurchaseManagementViewModel)],
            "Reports" => [typeof(ReportViewModel)],
            "Sales" => [typeof(SaleManagementViewModel)],
            "Settings" => [typeof(SettingsViewModel)],
            "Suppliers" => [typeof(SupplierManagementViewModel)],
            "Warranties" => [typeof(WarrantyManagementViewModel)],
            _ => throw new Exception(file)
        }
    };

    public static void Check(string root)
    {
        var rows = new List<string>();
        var assembly = typeof(IPageFeedback).Assembly;
        var counts = new Dictionary<string, int>();
        void Add(string file, int line, string type, string label, string target, string check)
        {
            counts[type] = counts.GetValueOrDefault(type) + 1;
            rows.Add(string.Join(",", new[] { file, line.ToString(), type, label, target, check }
                .Select(value => "\"" + value.Replace("\"","\"\"") + "\"")));
        }
        foreach (var path in new[] {"Resources/Styles","Views"}.SelectMany(dir =>
            Directory.GetFiles(Path.Combine(root, dir), "*.xaml", SearchOption.AllDirectories)).Order())
        {
            var file = Path.GetRelativePath(root,path).Replace('\\','/');
            var doc = XDocument.Load(path, LoadOptions.SetLineInfo);
            foreach (var item in doc.Descendants().Where(e => e.Name.LocalName is "Button" or "MenuItem" or
                "ToggleButton" or "CheckBox" or "RadioButton" or "RepeatButton"))
            {
                string Get(XName key) => (string?)item.Attribute(key) ?? "";
                var name = Get(X+"Name");
                var label = new[]{Get("AutomationProperties.Name"),Get("Content"),Get("Header"),Get("ToolTip"),name}
                    .FirstOrDefault(s => s != "") ?? "";
                if (label.Length == 0) throw new Exception($"Thiếu nhãn {file}");
                var target = new List<string>();
                var proofs = new List<string>();
                if (Get("Click") is { Length: > 0 } click)
                {
                    var owner = assembly.GetType((string)doc.Root!.Attribute(X+"Class")!, true)!;
                    if (owner.GetMethod(click, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public) == null)
                        throw new Exception($"{file} {click}");
                    target.Add(click);
                    proofs.Add("Có hàm xử lý trong " + owner.Name);
                }
                if (Get("Command") is { Length: > 0 } binding)
                {
                    if (binding.StartsWith("{TemplateBinding ", StringComparison.Ordinal))
                    {
                        var property = binding.Split(' ', '}')[1];
                        var style = item.Ancestors().First(e => e.Name.LocalName == "Style");
                        var setter = style.Elements().Single(e => e.Name.LocalName == "Setter"
                            && (string?)e.Attribute("Property") == property);
                        binding = (string?)setter.Attribute("Value") ?? throw new Exception($"{file} {property}");
                    }
                    var command = binding.Split(' ', ',', '}')[1].Replace("DataContext.","");
                    var owners = Owners(file,command);
                    foreach (var owner in owners)
                    {
                        var type = owner;
                        foreach (var part in command.Split('.'))
                            type = type.GetProperty(part)?.PropertyType ?? throw new Exception($"{file} {owner.Name}.{command}");
                        if (!typeof(ICommand).IsAssignableFrom(type)) throw new Exception($"{file} {command}");
                    }
                    target.Add(command);
                    proofs.Add("Có ICommand trong " + string.Join(", ",owners.Select(t => t.Name)));
                }
                if (target.Count == 0)
                {
                    var native = name switch
                    {
                        "RowActionButton" => "RowActions.ButtonClicked",
                        "PART_Button" => "DatePicker mở lịch",
                        "Missing" or "Found" => "XuLyDoiCheDo",
                        _ when Get("IsCancel") == "True" => "Đóng hộp thoại WPF",
                        _ when Get("IsChecked").StartsWith("{Binding") => Get("IsChecked"),
                        _ => throw new Exception($"Thiếu xử lý {file} {label}")
                    };
                    target.Add(native);
                    proofs.Add("Điều khiển WPF, trạng thái chọn hoặc sự kiện định tuyến");
                }
                Add(file, ((IXmlLineInfo)item).LineNumber, item.Name.LocalName, label,
                    string.Join(" + ", target), string.Join(" / ", proofs));
            }
        }
        foreach (var path in Directory.GetFiles(Path.Combine(root,"Views"),"*.cs",SearchOption.AllDirectories))
        {
            var source = File.ReadAllText(path);
            foreach (Match match in Regex.Matches(source, @"var (\w+) = new Button\b"))
            {
                if (!source.Contains(match.Groups[1].Value+".Click +=")) throw new Exception(path);
                Add(Path.GetRelativePath(root,path).Replace('\\','/'), source[..match.Index].Count(c => c == '\n')+1,
                    "Button (C#)", "In báo cáo", "InBaoCao", "Có đăng ký Click");
            }
        }
        File.WriteAllLines(Path.Combine(AppContext.BaseDirectory,"KiemTraNut.csv"),
            rows.Prepend("Tệp,Dòng,Loại,Nhãn hoặc tên,Lệnh hoặc sự kiện,Đối chiếu tĩnh"),new UTF8Encoding(true));
        Console.WriteLine($"PASS {rows.Count} controls / " + string.Join(", ",counts.Select(x => $"{x.Key} {x.Value}")));
    }
}
