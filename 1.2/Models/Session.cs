using System;
using System.Collections.Generic;

namespace CinemaApp.Models;

public partial class Session
{
    public int Id { get; set; }

    public int FilmId { get; set; }

    public int HallId { get; set; }

    public DateTime StartTime { get; set; }

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    public virtual Film Film { get; set; } = null!;

    public virtual Hall Hall { get; set; } = null!;
}
