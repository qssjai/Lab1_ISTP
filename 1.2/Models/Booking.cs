using System;
using System.Collections.Generic;

namespace CinemaApp.Models;

public partial class Booking
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public int SessionId { get; set; }

    public int SeatId { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Seat Seat { get; set; } = null!;

    public virtual Session Session { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
