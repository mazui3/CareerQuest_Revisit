using System;
using UnityEngine;
using UnityEngine.UI;
using QFramework;

namespace QFramework.Example
{
	// Generate Id:7bdb3a0d-26ad-4e57-9187-6b99e6b35b32
	public partial class UIMobileControlsPanel
	{
		public const string Name = "UIMobileControlsPanel";
		
		
		private UIMobileControlsPanelData mPrivateData = null;
		
		protected override void ClearUIComponents()
		{
			
			mData = null;
		}
		
		public UIMobileControlsPanelData Data
		{
			get
			{
				return mData;
			}
		}
		
		UIMobileControlsPanelData mData
		{
			get
			{
				return mPrivateData ?? (mPrivateData = new UIMobileControlsPanelData());
			}
			set
			{
				mUIData = value;
				mPrivateData = value;
			}
		}
	}
}
