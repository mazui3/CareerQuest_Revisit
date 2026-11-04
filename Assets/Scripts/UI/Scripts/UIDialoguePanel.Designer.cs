using System;
using UnityEngine;
using UnityEngine.UI;
using QFramework;

namespace QFramework.Example
{
	// Generate Id:2caf42ef-dbde-4694-a66b-d171efd6f028
	public partial class UIDialoguePanel
	{
		public const string Name = "UIDialoguePanel";
		
		[SerializeField]
		public TMPro.TextMeshProUGUI DialogText;
		[SerializeField]
		public TMPro.TextMeshProUGUI DialogName;
		
		private UIDialoguePanelData mPrivateData = null;
		
		protected override void ClearUIComponents()
		{
			DialogText = null;
			DialogName = null;
			
			mData = null;
		}
		
		public UIDialoguePanelData Data
		{
			get
			{
				return mData;
			}
		}
		
		UIDialoguePanelData mData
		{
			get
			{
				return mPrivateData ?? (mPrivateData = new UIDialoguePanelData());
			}
			set
			{
				mUIData = value;
				mPrivateData = value;
			}
		}
	}
}
