using System.Windows.Controls;
using System.Windows.Input;

namespace LVTN_HoangHung.Views.Purchases.Dialogs;

// Shared modal chrome; individual dialog contents inherit the page ViewModel.
public partial class PurchaseDialogHost : UserControl
{
    public PurchaseDialogHost() => InitializeComponent();

    public void FocusFirstElement() => DialogCard.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
}
