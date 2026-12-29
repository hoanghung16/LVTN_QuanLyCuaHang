using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace LVTN_HoangHung.Services;

// Chuyển tài liệu XPS của WPF sang PDF bằng chính máy in ảo đã chọn.
internal static class PdfPrintJob
{
    internal static void LuuTepPdf(string printer, byte[] document, string path)
    {
        // Chỉ thay tệp cũ sau khi trình điều khiển đã xuất tệp mới hoàn chỉnh.
        var temporary = Path.Combine(Path.GetDirectoryName(path)!, $"{Guid.NewGuid():N}.pdf");
        try
        {
            using var done = new ManualResetEvent(false);
            StartXpsPrintJob(printer, Path.GetFileNameWithoutExtension(path), temporary, IntPtr.Zero,
                done.SafeWaitHandle, IntPtr.Zero, 0, out var job, out var stream, IntPtr.Zero);
            try
            {
                try
                {
                    stream.Write(document, document.Length, out var written);
                    if (written != document.Length) throw new IOException("Không gửi đủ dữ liệu hóa đơn.");
                }
                finally { stream.Close(); }

                if (!done.WaitOne(TimeSpan.FromSeconds(60)))
                {
                    job.Cancel();
                    throw new TimeoutException("Máy in PDF chưa phản hồi.");
                }
                job.GetJobStatus(out var status);
                Marshal.ThrowExceptionForHR(status.Result);
                if (status.Completion != JobCompletion.Completed || new FileInfo(temporary).Length == 0)
                    throw new IOException("Máy in không hoàn tất tệp PDF.");
            }
            finally
            {
                Marshal.ReleaseComObject(stream);
                Marshal.ReleaseComObject(job);
            }
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    // Giao diện Windows SDK xpsprint.h. Thứ tự phương thức theo bảng hàm COM.
    [DllImport("XpsPrint.dll", CharSet = CharSet.Unicode, ExactSpelling = true, PreserveSig = false)]
    private static extern void StartXpsPrintJob(string printer, string name, string output, IntPtr progress,
        SafeWaitHandle completion, IntPtr pages, int pageCount, out IXpsPrintJob job,
        out IXpsPrintJobStream stream, IntPtr ticketStream);

    private enum JobCompletion { InProgress, Completed, Cancelled, Failed }

    [StructLayout(LayoutKind.Sequential)]
    private struct JobStatus
    {
        public int JobId, Document, Page, PageTotal;
        public JobCompletion Completion;
        public int Result;
    }

    [ComImport, Guid("5ab89b06-8194-425f-ab3b-d7a96e350161"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IXpsPrintJob
    {
        void Cancel();
        void GetJobStatus(out JobStatus status);
    }

    [ComImport, Guid("7a77dc5f-45d6-4dff-9307-d8cb846347ca"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IXpsPrintJobStream
    {
        void Read(IntPtr buffer, int size, out int read);
        void Write([In, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] byte[] buffer, int size, out int written);
        void Close();
    }
}
