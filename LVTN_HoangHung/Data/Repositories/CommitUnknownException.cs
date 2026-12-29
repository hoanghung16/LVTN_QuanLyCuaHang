using Microsoft.EntityFrameworkCore.Storage;

namespace LVTN_HoangHung.Data.Repositories;

// Mất phản hồi khi commit khác với lỗi xảy ra trước khi gửi lệnh commit.
internal sealed class CommitUnknownException(int id, Exception cause)
    : Exception($"Chưa xác định kết quả ghi mã {id}.", cause)
{
    public int Id { get; } = id;

    public static async Task XacNhanGiaoDichAsync(IDbContextTransaction transaction, int id)
    {
        try { await transaction.CommitAsync(); }
        catch (Exception ex) { throw new CommitUnknownException(id, ex); }
    }
}
