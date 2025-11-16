namespace TStuff.Notifications.Core
{
    public interface INotificationService<T> where T : class
    {
        Task SendAsync(T notification);
    }
} 
