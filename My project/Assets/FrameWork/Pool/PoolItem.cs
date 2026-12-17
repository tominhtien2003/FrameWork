using System;
using UnityEngine;

namespace FrameWork
{
	public abstract class PoolItem : MonoBehaviour
	{
		internal int PoolIndex = -1;
		internal float ExpireTime;
		protected internal IPool OwnerPool;
		internal bool RegisteredAutoReturn;

		public virtual bool CanAutoReturn()
		{
			return true;
		}

		public virtual void OnInit() { }

		public virtual void OnGet() { }

		public virtual void OnReturn() { }

		public void ReturnToPool()
		{
			if (OwnerPool == null)
			{
				Debug.LogError($"{name} OwnerPool is NULL.");
				return;
			}

			OwnerPool.Return(this);
		}

		/// <summary>
		/// Lên lịch trả item về pool bằng Time.time. PoolManager sở hữu pool sẽ
		/// xử lý lịch này mà không tạo coroutine hoặc allocation mỗi frame.
		/// </summary>
		public bool AutoReturnAfter(float delay)
		{
			if (OwnerPool == null)
			{
				Debug.LogError($"{name} OwnerPool is NULL.");
				return false;
			}

			return OwnerPool.ScheduleAutoReturn(this, delay);
		}

		/// <summary>
		/// Overload tương thích với API cũ. Callback chỉ được gọi khi item đã
		/// được đăng ký auto-return thành công.
		/// </summary>
		public void AutoReturnAfter(float delay, Action<PoolItem> onRegister)
		{
			if (AutoReturnAfter(delay))
			{
				onRegister?.Invoke(this);
			}
		}

		public void CancelAutoReturn()
		{
			OwnerPool?.CancelAutoReturn(this);
		}

		public virtual void ActivePool()
		{
			gameObject.SetActive(true);
		}

		public virtual void DeActivePool()
		{
			gameObject.SetActive(false);
		}
	}
}
