namespace FrameWork
{
    public enum UIState
    {
        // Đã ẩn hoàn toàn; GameObject có thể vẫn bật nếu không chọn tự tắt sau khi ẩn.
        Hidden,
        // Đang chạy hiệu ứng mở, chưa bật tương tác.
        Showing,
        // Đã mở hoàn toàn và được phép tương tác.
        Visible,
        // Đang chạy hiệu ứng đóng, tương tác đã bị tắt.
        Hiding
    }
    
    public enum PopupOpenMode
    {
        // Chờ đến khi không còn popup đang mở hoặc đang đóng rồi mới mở popup này.
        Queue,
        // Hủy hàng chờ, đóng các popup khác rồi mở popup được yêu cầu.
        Replace,
        // Mở ngay phía trên các popup hiện tại; không tự khóa tương tác của popup bên dưới.
        Overlay
    }
}
