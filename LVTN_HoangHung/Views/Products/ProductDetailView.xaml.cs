using System.Windows.Controls;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Products;
// View chi tiết kế thừa DataContext; hỗ trợ chuyển tab và focus ô tên.
public partial class ProductDetailView : UserControl
{
    public ProductDetailView() => InitializeComponent();
    public void FocusName()
    {
        if (DataContext is ProductManagementViewModel vm)
            vm.SelectedDetailTab = 0;
        UpdateLayout();
        EditName.BringIntoView();
        EditName.Focus();
        EditName.SelectAll();
    }
}
