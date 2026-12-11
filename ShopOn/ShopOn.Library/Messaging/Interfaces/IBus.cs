using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShopOn.Library.Messaging.Interfaces;

public interface IBus
{
    Task SendNotificationAsync(string message, string queueName, CancellationToken token = default);
}
