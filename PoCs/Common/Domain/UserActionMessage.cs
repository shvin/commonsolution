namespace Domain
{
    public class UserActionMessage
    {
        public string UserId { get; set; }
        public string ConnectionId { get; set; }
        public string Action { get; set; }
        public string Payload { get; set; }
    }
}
