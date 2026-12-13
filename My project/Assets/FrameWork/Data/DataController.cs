using UnityEngine;

namespace FrameWork
{

    public partial class DataController : MonoBehaviour
    {
    	public static DataController Instance;

        #region GET SET DATA

        //USER
        public static int UserMoney
    	{
            get => Instance == null ? PrefData.UserMoney : _userMoney;
    		set
    		{
    			_userMoney = value;
    			PrefData.UserMoney = value;
    		}
    	}
	
    	public static int UserLevel
    	{
            get => Instance == null ? PrefData.UserLevel : _userLevel;
    		set
    		{
    			_userLevel = value;
    			PrefData.UserLevel = value;
    		}
    	}

    	#endregion

    	#region SETTING

    	public static bool Setting_Music
    	{
            get => Instance == null ? PrefData.SettingMusic : _settingMusic;
    		set
    		{
    			_settingMusic = value;
    			PrefData.SettingMusic = value;
    		}
    	}
	
    	public static bool Setting_SFX
    	{
            get => Instance == null ? PrefData.SettingSFX : _settingSFX;
    		set
    		{
    			_settingSFX = value;
    			PrefData.SettingSFX = value;
    		}
    	}
	
    	//Slider
    	/*
    	public static float Setting_Music
    	{
    		get => _settingMusic;
    		set
    		{
    			_settingMusic = value;
    			UserData.SettingMusic = value;
    		}
    	} 
	
    	public static float Setting_SFX
    	{
    		get => _settingSfx;
    		set
    		{
    			_settingSfx = value;
    			UserData.SettingSFX = value;
    		}
    	}
    	*/
  

    	public static bool Setting_Vibrate
    	{
            get => Instance == null ? PrefData.SettingVibrate : _settingVibrate;
    		set
    		{
    			_settingVibrate = value;
    			PrefData.SettingVibrate = value;
    		}
    	}

    	#endregion

    	#region CACHE

    	//USER
    	private static int _userMoney;
    	private static int _userLevel;
    	private static int _userRound;
    	private static int _userSkin;
    	private static int _userSkinType;
	
    	//SETTING
    	private static bool _settingMusic;
    	private static bool _settingSFX;
    	private static bool _settingVibrate;
    	#endregion
	
        private void Awake()
    	{
    		if (Instance != null)
    		{
    			Destroy(this);
    			return;
    		}
		
    		Instance = this;
    		_userMoney = PrefData.UserMoney;
    		_userLevel = PrefData.UserLevel;

    		_settingMusic = PrefData.SettingMusic;
    		_settingSFX = PrefData.SettingSFX;
    		_settingVibrate = PrefData.SettingVibrate;
        }
    }

}
