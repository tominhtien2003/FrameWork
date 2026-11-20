using UnityEngine.Scripting.APIUpdating;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    [Serializable]
    [MovedFrom("FrameWork.DailyLogin")]
    public sealed class DailyLoginDay
    {
        public string Title;
        public string Description;
        public Sprite Icon;
        public List<TaskReward> Rewards = new List<TaskReward>();

        internal DailyLoginDay Copy()
        {
            var copy = (DailyLoginDay)MemberwiseClone();
            copy.Rewards = new List<TaskReward>();
            if (Rewards != null)
                foreach (var reward in Rewards) copy.Rewards.Add(reward?.Copy());
            return copy;
        }
    }

    [CreateAssetMenu(fileName = "DailyLoginConfig", menuName = "FrameWork/Daily Login/Config")]
    [MovedFrom("FrameWork.DailyLogin")]
    public sealed class DailyLoginConfig : ScriptableObject
    {
        public string SaveKey = "framework.daily_login.v1";
        [Tooltip("Thứ tự ngày nhận thưởng. Hết danh sách sẽ lặp lại từ đầu vào ngày tiếp theo.")]
        public List<DailyLoginDay> Days = new List<DailyLoginDay>();
    }
}
