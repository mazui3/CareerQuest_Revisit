using System;
using UnityEngine;
using UnityEngine.UI;
using QFramework;

namespace QFramework.Example
{
	// Generate Id:a2d33c59-69fa-49b2-ad97-df33ae73172b
	public partial class UIGameHUD
	{
		public const string Name = "UIGameHUD";
		
		[SerializeField]
		public TMPro.TextMeshProUGUI Timer;
		
		private UIGameHUDData mPrivateData = null;
		
		protected override void ClearUIComponents()
		{
			Timer = null;
			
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
