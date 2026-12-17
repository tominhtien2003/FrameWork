using System;
using UnityEngine;

namespace FrameWork
{
    public enum PlacementStatus
    {
        NoTarget,
        OutsideBoard,
        Blocked,
        Occupied,
        Available
    }

    /// <summary>Lưới kích thước cố định. Kiểm tra và giữ ô dùng chung một mảng đã cấp phát lúc tạo.</summary>
    public sealed class PlacementBoard
    {
        private const int BlockedCell = -1;
        // 0 là ô trống, -1 là ô cấm, số dương là ID của lượt giữ ô.
        private readonly int[] cells;
        private int nextId;
        internal ulong Revision { get; private set; }

        public int Width { get; }
        public int Height { get; }

        public PlacementBoard(int width, int height)
        {
            if (width <= 0 || (long)width * height > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0)
                throw new ArgumentOutOfRangeException(nameof(height));

            Width = width;
            Height = height;
            cells = new int[width * height];
        }

        /// <summary>Bật hoặc tắt cấm đặt trên một ô. Ô đang có chủ phải được giải phóng trước.</summary>
        public bool TrySetBlocked(Vector2Int cell, bool blocked)
        {
            if (!Contains(cell, Vector2Int.one))
                return false;

            int index = cell.y * Width + cell.x;
            if (cells[index] > 0)
                return false;

            Revision++;
            cells[index] = blocked ? BlockedCell : 0;
            return true;
        }

        public PlacementStatus Check(Vector2Int origin, Vector2Int size)
        {
            if (!Contains(origin, size))
                return PlacementStatus.OutsideBoard;

            for (int row = 0; row < size.y; row++)
            {
                int index = (origin.y + row) * Width + origin.x;
                for (int column = 0; column < size.x; column++, index++)
                {
                    int cell = cells[index];
                    if (cell != 0)
                        return cell == BlockedCell ? PlacementStatus.Blocked : PlacementStatus.Occupied;
                }
            }

            return PlacementStatus.Available;
        }

        /// <summary>Kiểm tra toàn bộ vùng trước khi ghi, để lỗi ở một ô không giữ nhầm các ô còn lại.</summary>
        public bool TryReserve(Vector2Int origin, Vector2Int size, out PlacementReservation reservation)
        {
            reservation = default;
            if (nextId == int.MaxValue || Check(origin, size) != PlacementStatus.Available)
                return false;

            int id = ++nextId;
            Fill(origin, size, id);
            reservation = new PlacementReservation(this, origin, size, id);
            return true;
        }

        internal PlacementBoard Copy()
        {
            var result = new PlacementBoard(Width, Height);
            Array.Copy(cells, result.cells, cells.Length);
            result.nextId = nextId;
            return result;
        }

        internal void Commit(PlacementBoard staged)
        {
            Array.Copy(staged.cells, cells, cells.Length);
            nextId = staged.nextId;
            Revision++;
        }

        internal bool Release(Vector2Int origin, Vector2Int size, int id)
        {
            // Ô góc phải còn đúng chủ cũ. Nếu vùng đã được giải phóng và dùng lại,
            // reservation cũ không được xóa chỗ của vật thể mới.
            if (cells[origin.y * Width + origin.x] != id)
                return false;

            Fill(origin, size, 0);
            return true;
        }

        private bool Contains(Vector2Int origin, Vector2Int size)
        {
            return size.x > 0 && size.y > 0 && origin.x >= 0 && origin.y >= 0 &&
                origin.x <= Width - size.x && origin.y <= Height - size.y;
        }

        private void Fill(Vector2Int origin, Vector2Int size, int value)
        {
            Revision++;
            for (int row = 0; row < size.y; row++)
            {
                int index = (origin.y + row) * Width + origin.x;
                for (int column = 0; column < size.x; column++, index++)
                    cells[index] = value;
            }
        }
    }

    /// <summary>Thông tin giữ chỗ dạng giá trị để trả về cho bên đặt mà không tạo object mới.</summary>
    public readonly struct PlacementReservation
    {
        private readonly PlacementBoard board;
        private readonly int id;

        public Vector2Int Origin { get; }
        public Vector2Int Size { get; }

        internal PlacementReservation(PlacementBoard board, Vector2Int origin, Vector2Int size, int id)
        {
            this.board = board;
            this.id = id;
            Origin = origin;
            Size = size;
        }

        /// <summary>Trả ô cho lưới. Trả false nếu reservation rỗng hoặc đã được giải phóng.</summary>
        internal bool ReleaseFrom(PlacementBoard copy) => copy.Release(Origin, Size, id);
        internal PlacementReservation Rebind(PlacementBoard target) => new PlacementReservation(target, Origin, Size, id);
        public bool Release() => board != null && board.Release(Origin, Size, id);
    }
}
