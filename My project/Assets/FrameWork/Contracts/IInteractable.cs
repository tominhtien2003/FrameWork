using UnityEngine;

namespace FrameWork
{
    /// <summary>Ngữ cảnh tương tác dạng struct gọn nhẹ, dùng chung cho 2D/3D.</summary>
    public readonly struct InteractionContext
    {
        public readonly int ActorId;
        public readonly Vector3 Position;
        public readonly int ActionIndex;

        public InteractionContext(int actorId, Vector3 position, int actionIndex = 0)
        {
            ActorId = actorId;
            Position = position;
            ActionIndex = actionIndex;
        }
    }

    /// <summary>Hợp đồng đối tượng có thể tương tác (rương, cửa, NPC, vật phẩm...).</summary>
    public interface IInteractable
    {
        bool CanInteract(in InteractionContext context);
        bool TryInteract(in InteractionContext context);
    }

    /// <summary>Callback vòng đời khi đối tượng được thuê/trả qua Pool.</summary>
    public interface IPoolable
    {
        void OnSpawned();
        void OnDespawned();
    }
}
