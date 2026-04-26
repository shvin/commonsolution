using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Enums
{
    public enum TimeScope
    {
        PerDay,   // Limit applies on a daily basis
        PerWeek,  // Limit applies on a weekly basis
        PerMonth, // Limit applies on a monthly basis
        NoLimit   // No time-based limit
    }
}