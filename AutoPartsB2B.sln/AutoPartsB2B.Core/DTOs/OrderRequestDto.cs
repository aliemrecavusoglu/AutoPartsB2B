using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AutoPartsB2B.Core.DTOs
{
    public class OrderRequestDto
    {
        [Required, MinLength(1)]
        public List<CartItemDto> Items { get; set; } = new();
    }
}
