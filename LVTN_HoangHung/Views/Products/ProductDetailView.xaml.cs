using System.Windows.Controls;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Products;

public partial class ProductDetailView : UserControl
{
    public ProductDetailView() => InitializeComponent();

    public void FocusClose()
    {
        DetailScroll.ScrollToTop();
        CloseDetail.Focus();
    }

    public void FocusName()
    {
        if (DataContext is not ProductManagementViewModel { IsDetailOpen: true, IsEditingProduct: true })
            return;
        UpdateLayout();
        EditName.BringIntoView();
        EditName.Focus();
        EditName.SelectAll();
    }
}
