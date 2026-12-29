using CommunityToolkit.Mvvm.ComponentModel;

namespace LVTN_HoangHung.Validation;

// Các bản nhập dùng cùng INotifyDataErrorInfo cho lỗi từng trường.
public abstract class FormModel : ObservableValidator
{
    public void KiemTraHopLe() => ValidateAllProperties();
}
