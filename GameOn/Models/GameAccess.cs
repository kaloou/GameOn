using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace GameOn.Models
{
    public class GameAccess
    {
		private readonly int departmentId;

		public int DepartmentId
		{
			get { return departmentId; }
		}

		private readonly int gameId;

		public int GameId
		{
			get { return gameId; }
		}

		private readonly string gameName;

		public string GameName
		{
			get { return gameName; }
		}

		private bool isAllowed;

		public bool IsAllowed
		{
			get { return isAllowed; }
            set { isAllowed = value; }
        }


		private bool isAllowedByDefault;

		public bool IsAllowedByDefault
        {
			get { return isAllowedByDefault; }
			private set { isAllowedByDefault = value; }
		}

		public bool  IsModified => IsAllowed != IsAllowedByDefault;

		public GameAccess(int departmentId, int gameId, string gameName, bool isAllowed)
		{
			this.departmentId = departmentId;
            this.gameId = gameId;
            this.gameName = gameName;
            this.isAllowed = isAllowed;
            IsAllowedByDefault = isAllowed;
		}

		public void AcceptChanges()
		{
			IsAllowedByDefault = IsAllowed;
		}
	}
}
