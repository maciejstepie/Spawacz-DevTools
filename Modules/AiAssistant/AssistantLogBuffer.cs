using System;
using System.Text;
using Microsoft.Extensions.Logging;

namespace Spawacz_DevTools
{
	internal sealed class AssistantLogBuffer : ILoggerProvider
	{
		private const int MaxLength = 64000;
		private readonly StringBuilder _text = new StringBuilder();

		public void Append(string text)
		{
			if (string.IsNullOrEmpty(text)) return;
			lock (_text)
			{
				_text.AppendLine(text);
				if (_text.Length > MaxLength) _text.Remove(0, _text.Length - MaxLength);
			}
		}

		public string Snapshot()
		{
			lock (_text) return _text.ToString();
		}

		public ILogger CreateLogger(string categoryName) => new BufferLogger(this, categoryName);
		public void Dispose() { }

		private sealed class BufferLogger : ILogger
		{
			private readonly AssistantLogBuffer _buffer;
			private readonly string _category;

			public BufferLogger(AssistantLogBuffer buffer, string category) { _buffer = buffer; _category = category; }
			public IDisposable BeginScope<TState>(TState state) where TState : notnull => null;
			public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;
			public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
			{
				if (!IsEnabled(logLevel)) return;
				string message = formatter(state, exception);
				_buffer.Append($"{DateTimeOffset.Now:O} [{logLevel}] {_category}: {message}" +
					(exception == null ? "" : Environment.NewLine + exception));
			}
		}
	}
}
