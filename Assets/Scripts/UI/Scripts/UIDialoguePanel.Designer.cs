using System;
using UnityEngine;
using UnityEngine.UI;
using QFramework;

namespace QFramework.Example
{
	// Generate Id:a1c36af1-02ae-486a-8e23-c4bffafe7bbb
	public partial class UIDialoguePanel
	{
		public const string Name = "UIDialoguePanel";
		
		[SerializeField]
		public TMPro.TextMeshProUGUI DialogText;
		[SerializeField]
		public TMPro.TextMeshProUGUI NameText;
		
		private UIDialoguePanelData mPrivateData = null;
		
		protected override void ClearUIComponents()
		{
			DialogText = null;
			NameText = null;
			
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
