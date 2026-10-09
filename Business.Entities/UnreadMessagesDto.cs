using Business.Entities.Security;

namespace Business.Entities
{
    //Un chat con mensajes que el negocio le mando al usuario y el usuario todavia no leyo. Vive en Business.Entities y
    //no en Business.Dto porque lleva User y Shop, y Business.Dto no referencia a las entities.
    public class UnreadMessagesDto
    {
        public User User { get; set; }
        public Shop Shop { get; set; }
        public int Count { get; set; }
        public int ChatId { get; set; }
    }
}
