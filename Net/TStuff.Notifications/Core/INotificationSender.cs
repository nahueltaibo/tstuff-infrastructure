namespace TStuff.Notifications.Core
{
    public interface INotificationSender<T> where T : class
    {
        Task SendAsync(T notification);
    }
} 
