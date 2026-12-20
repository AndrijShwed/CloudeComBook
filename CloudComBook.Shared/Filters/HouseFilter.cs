using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CloudComBook.Shared.Filters
{
    public class HouseFilter
    {
        public int? StarostynDistrictId { get; set; }
        public int? VillageId { get; set; }
        public int? StreetId { get; set; }
        public string? HouseNumb { get; set; }
    }
}
