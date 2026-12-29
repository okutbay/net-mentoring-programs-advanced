using ShopOn.Library.Models;

using System.ComponentModel.DataAnnotations;

namespace ShopOn.Carting.Application.Models;

public class CartItemDto : BaseModel
{
    [Required]
    public string CartId { get; set; }

    [Required]
    public int ProductId { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; }

    public string Image { get; set; }

    [Range(0, double.MaxValue)]
    public decimal Price { get; set; }

    [Range(1, 99)]
    public int Quantity { get; set; }
}
