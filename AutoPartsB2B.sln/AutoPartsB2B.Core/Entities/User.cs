using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AutoPartsB2B.Core.Entities
{
    public class User
    {
        public int Id { get; set; }
        public string FullName { get; set; } = "";
        public string Role { get; set; } = "Dealer";
        public string Username { get; set; } = "";
        public string PasswordHash { get; set; } = "";
        public decimal DiscountRate { get; set; } = 0.15m;  //Varsayılan indirim oranı %15
    }
}