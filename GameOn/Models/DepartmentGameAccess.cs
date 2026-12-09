using System;
using System.Collections.Generic;
using System.Text;

namespace GameOn.Models
{
    public class DepartmentGameAccess
    {
        private readonly int departmentId;

        public int DepartmentId
        {
            get { return departmentId; }
        }

        private readonly int companyId;

        public int CompanyId
        {
            get { return companyId; }
        }

        private readonly string departmentName;

        public string DepartmentName
        {
            get { return departmentName; }
        }

        private readonly List<GameAccess> games = new();
        public IReadOnlyList<GameAccess> Games
        {
            get { return games; }
        }

        public DepartmentGameAccess(int departmentId, int companyId, string departmentName, List<GameAccess> games)
        {
            this.departmentId = departmentId;
            this.companyId = companyId;
            this.departmentName = departmentName;
            this.games = games;
        }
    }
}
