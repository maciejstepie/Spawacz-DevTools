using System;
using System.Threading.Channels;

namespace Spawacz_DevTools
{
	internal sealed class AssistantHotkeySignal
	{
		private readonly object _lock = new object();
		private Channel<bool> _subscriber;
		private bool _available;

		public bool Available { get { lock (_lock) return _available; } }

		public void SetAvailable(bool available)
		{
			lock (_lock)
			{
				_available = available;
				if (!available) _subscriber?.Writer.TryComplete();
				if (!available) _subscriber = null;
			}
		}

		public ChannelReader<bool> Subscribe()
		{
			lock (_lock)
			{
				if (!_available || _subscriber != null) return null;
				_subscriber = Channel.CreateUnbounded<bool>();
				return _subscriber.Reader;
			}
		}

		public void Publish(bool pressed)
		{
			lock (_lock) _subscriber?.Writer.TryWrite(pressed);
		}

		public void Unsubscribe(ChannelReader<bool> reader)
		{
			lock (_lock)
			{
				if (_subscriber?.Reader != reader) return;
				_subscriber.Writer.TryComplete();
				_subscriber = null;
			}
		}
	}
}
