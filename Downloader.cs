using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace Spawacz_DevTools_Library
{

	internal class Range
	{
		public long Start { get; set; }
		public long End { get; set; }
	}

	public class DownloadResult
	{
		public long Size { get; set; }
		public string? FilePath { get; set; }
		public TimeSpan TimeTaken { get; set; }
		public int ParallelDownloads { get; set; }
	}
	public class Downloader : UserControl
	{

		public bool validateSSL { get; set; }
		int numberOfParallelDownloads { get; set; }

		TextBlock textblock;
		public Downloader(TextBlock block, int numberOfParallelDownloads = 0, bool validateSSL = false)
		{
			ServicePointManager.Expect100Continue = false;
			ServicePointManager.DefaultConnectionLimit = 100;
			ServicePointManager.MaxServicePointIdleTime = 1000;

			this.numberOfParallelDownloads = numberOfParallelDownloads;
			this.validateSSL = validateSSL;
			this.textblock = block;

		}
		public DownloadResult Download(string fileUrl, string destinationFolderPath, string? fileName = null)
		{
			if (!validateSSL)
			{
				ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };
			}

			Uri uri = new(fileUrl);

			//Calculate destination path  
			string destinationFilePath = fileName != null ? Path.Combine(destinationFolderPath, fileName) : Path.Combine(destinationFolderPath, uri.Segments.Last());

			DownloadResult result = new() { FilePath = destinationFilePath };

			//Handle number of parallel downloads  
			if (numberOfParallelDownloads <= 0)
			{
				numberOfParallelDownloads = Environment.ProcessorCount;
			}

			#region Get file size  
			WebRequest webRequest = HttpWebRequest.Create(fileUrl);
			webRequest.Method = "HEAD";
			long responseLength;
			using (WebResponse webResponse = webRequest.GetResponse())
			{
				responseLength = long.Parse(s: webResponse.Headers.Get("Content-Length"));
				result.Size = responseLength;
			}
			#endregion

			if (File.Exists(destinationFilePath))
			{
				File.Delete(destinationFilePath);
			}

			using (FileStream destinationStream = new FileStream(destinationFilePath, FileMode.Append))
			{
				ConcurrentDictionary<int, String> tempFilesDictionary = new();

				#region Calculate ranges  
				List<Range> readRanges = new List<Range>();
				for (int chunk = 0; chunk < numberOfParallelDownloads - 1; chunk++)
				{
					var range = new Range()
					{
						Start = chunk * (responseLength / numberOfParallelDownloads),
						End = ((chunk + 1) * (responseLength / numberOfParallelDownloads)) - 1
					};
					readRanges.Add(range);
				}


				readRanges.Add(new Range()
				{
					Start = readRanges.Any() ? readRanges.Last().End + 1 : 0,
					End = responseLength - 1
				});

				#endregion

				DateTime startTime = DateTime.Now;

				#region Parallel download  

				int index = 0;
				_ = Parallel.ForEach(readRanges, new ParallelOptions() { MaxDegreeOfParallelism = numberOfParallelDownloads }, readRange =>
				  {
					  HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(fileUrl);
					  httpWebRequest.Method = "GET";
					  httpWebRequest.AddRange(readRange.Start, readRange.End);
					  using (HttpWebResponse httpWebResponse = httpWebRequest.GetResponse() as HttpWebResponse)
					  {
						  string tempFilePath = Path.GetTempFileName();
						  using (var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.Write))
						  {
							  httpWebResponse.GetResponseStream().CopyTo(fileStream);
							  tempFilesDictionary.TryAdd((int)index, tempFilePath);
						  }
					  }
					  index++;

				  });

				result.ParallelDownloads = index;

				#endregion

				result.TimeTaken = DateTime.Now.Subtract(startTime);

				#region Merge to single file  
				foreach (var tempFile in tempFilesDictionary.OrderBy(b => b.Key))
				{
					byte[] tempFileBytes = File.ReadAllBytes(tempFile.Value);
					destinationStream.Write(tempFileBytes, 0, tempFileBytes.Length);
					File.Delete(tempFile.Value);
				}
				#endregion


				return result;
			}


		}
	}
}
