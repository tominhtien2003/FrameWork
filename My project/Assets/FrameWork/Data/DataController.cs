using UnityEngine;

namespace FrameWork
{

    public partial class DataController : MonoBehaviour
    {
    	public static DataController Instance;

        public static int UserMoney
        {
            get => PrefData.UserMoney;
            set => PrefData.UserMoney = value;
        }

        public static int UserLevel
        {
            get => PrefData.UserLevel;
            set => PrefData.UserLevel = value;
        }

        public static bool Setting_Music
        {
            get => PrefData.SettingMusic;
            set => PrefData.SettingMusic = value;
        }

        public static bool Setting_SFX
        {
            get => PrefData.SettingSFX;
            set => PrefData.SettingSFX = value;
        }

        public static bool Setting_Vibrate
        {
            get => PrefData.SettingVibrate;
            set => PrefData.SettingVibrate = value;
        }

        private void Awake()
    	{
    		if (Instance != null)
    		{
    			Destroy(this);
    			return;
    		}
		
    		Instance = this;
        }
    }

}
