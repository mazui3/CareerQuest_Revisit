using System;
using UnityEngine;
using UnityEngine.UI;
using QFramework;

namespace QFramework.Example
{
	// Generate Id:8b2beb96-fb70-4852-bb28-f1bcf19d17d6
	public partial class UIGameHUD
	{
		public const string Name = "UIGameHUD";
		
		[SerializeField]
		public TMPro.TextMeshProUGUI Timer;
		[SerializeField]
		public TMPro.TextMeshProUGUI Mission;
		[SerializeField]
		public UnityEngine.GameObject ActionUI;
		
		private UIGameHUDData mPrivateData = null;
		
		protected override void ClearUIComponents()
		{
			Timer = null;
			Mission = null;
			ActionUI = null;
			
			mData = null;
		}
		
		public UIGameHUDData Data
		{
			get
			{
				return mData;
			}
		}
		
		UIGameHUDData mData
		{
			get
			{
				return mPrivateData ?? (mPrivateData = new UIGameHUDData());
			}
			set
			{
				mUIData = value;
				mPrivateData = value;
			}
		}
	}
}
