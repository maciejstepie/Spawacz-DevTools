using Spawacz_DevTools;
using Spawacz_DevTools.Libraries;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Spawacz_DevTools_Library
{

	internal class Range
	{
		public long Start { get; set; }
		public long End { get; set; }
		public string Uuid { get; set; }
		public string FileName { get; set; }
		public long FileSize { get; internal set; }
	}

	public class DownloadResult
	{
		public long Size { get; set; }
		public string FilePath { get; set; }
		public TimeSpan TimeTaken { get; set; }
		public int ParallelDownloads { get; set; }
	}
	public class Downloader
	{

		public bool ValidateSSL { get; set; }
		int NumberOfParallelDownloads { get; set; }
		public RichTextBox TextBox1 { get; }

		private readonly Panel progressBarPanel;
		private readonly bool TryUntilDone;
		private readonly bool skipExisted;

		public Downloader(DownloaderOptions dO)
		{
			this.NumberOfParallelDownloads = dO.NumberOfParallelDownloads;
			this.ValidateSSL = false;
			this.TextBox1 = dO.logsTextBox;
			this.progressBarPanel = dO.progressBarPanel;
			this.TryUntilDone = dO.TryUntilDone;
			this.skipExisted = dO.skipExisted;
		}

		public void Download(List<string> fileUrls, string destinationFolderPath, string fileName = null)
		{
			using var handler = new SocketsHttpHandler
			{
				MaxConnectionsPerServer = 100,
				PooledConnectionIdleTimeout = TimeSpan.FromSeconds(1)
			};
			if (!ValidateSSL)
				handler.SslOptions.RemoteCertificateValidationCallback = delegate { return true; };
			using var client = new HttpClient(handler);
			client.DefaultRequestHeaders.ExpectContinue = false;

			ClearProgressBars();
			Log($"Start task. {fileUrls.Count} files to download...");
			DateTime startTaskTime = DateTime.Now;

			foreach (string fileUrl in fileUrls)
			{
				Uri uri = new Uri(fileUrl);

				//Calculate destination path
				if (fileUrls.Count > 1)
				{
					fileName = uri.Segments.Last();
				}
				else
				{
					fileName = (fileName != null && fileName != "") ? fileName : uri.Segments.Last();
				}

				string destinationFilePath = Path.Combine($"{destinationFolderPath}/download", fileName);

				DownloadResult result = new DownloadResult() { FilePath = destinationFilePath };

				//Handle number of parallel downloads  
				if (NumberOfParallelDownloads <= 0)
				{
					NumberOfParallelDownloads = Environment.ProcessorCount;
				}

				#region Get file size  
				long responseLength;
				using (var head = new HttpRequestMessage(HttpMethod.Head, fileUrl))
				using (HttpResponseMessage webResponse = client.Send(head, HttpCompletionOption.ResponseHeadersRead))
				{
					webResponse.EnsureSuccessStatusCode();
					responseLength = webResponse.Content.Headers.ContentLength
						?? throw new InvalidDataException("The server did not provide Content-Length.");
					result.Size = responseLength;
				}
				#endregion

				if (File.Exists(destinationFilePath))
				{
					if (skipExisted)
					{
						Log($"Skipping: {fileName}...");
						continue;
					}
					File.Delete(destinationFilePath);
				}

				string directory = Path.GetDirectoryName(destinationFilePath);
				Directory.CreateDirectory(directory);

				using (FileStream destinationStream = new FileStream(destinationFilePath, FileMode.Append))
				{
					ConcurrentDictionary<int, String> tempFilesDictionary = new ConcurrentDictionary<int, string>();

					#region Calculate ranges  
					List<Range> readRanges = new List<Range>();
					for (int chunk = 0; chunk < NumberOfParallelDownloads - 1; chunk++)
					{
						Range range = new Range()
						{
							Start = chunk * (responseLength / NumberOfParallelDownloads),
							End = ((chunk + 1) * (responseLength / NumberOfParallelDownloads)) - 1,
							FileName = fileName,
							Uuid = Guid.NewGuid().ToString() + chunk.ToString(),
							FileSize = result.Size,
						};
						readRanges.Add(range);
					}

					result.ParallelDownloads = readRanges.Count;

					readRanges.Add(new Range()
					{
						Start = readRanges.Any() ? readRanges.Last().End + 1 : 0,
						End = responseLength - 1,
						FileName = fileName,
						Uuid = Guid.NewGuid().ToString() + readRanges.Count,
						FileSize = result.Size,
					});

					#endregion

					DateTime startTime = DateTime.Now;

					#region Parallel download  


					tempFilesDictionary = PararellDownload(readRanges, fileUrl, client);

					do
					{
						if (tempFilesDictionary.Count != readRanges.Count)
						{
							if (TryUntilDone)
							{
								Log("There was some errors, lets try once again...");
								List<Range> tmp = readRanges.FindAll(element => !tempFilesDictionary.ContainsKey((int)element.Start));

								foreach (var item in PararellDownload(tmp, fileUrl, client))
								{
									tempFilesDictionary.TryAdd(item.Key, item.Value);
								}
							}
							else
							{
								Log("There was some errors, but retry is disabled...");
								break;
							}

						}


					} while (tempFilesDictionary.Count != readRanges.Count);



					//return null;

					#endregion

					result.TimeTaken = DateTime.Now.Subtract(startTime);
					Log($"Download completed in {result.TimeTaken.TotalSeconds}s...");
					Log("Merging chunks...");
					#region Merge to single file  

					foreach (var tempFile in tempFilesDictionary.OrderBy(b => b.Key))
					{
						byte[] tempFileBytes = File.ReadAllBytes(tempFile.Value);
						destinationStream.Write(tempFileBytes, 0, tempFileBytes.Length);
						File.Delete(tempFile.Value);
					}
					#endregion
					Log($"Merging of file completed: {fileName}");


				}
			}

			Log($"Task completed in {DateTime.Now.Subtract(startTaskTime).TotalSeconds}s...");
		}


		ConcurrentDictionary<int, string> PararellDownload(List<Range> readRanges, string fileUrl, HttpClient client)
		{
			ConcurrentDictionary<int, String> tempFilesDictionary = new ConcurrentDictionary<int, string>();

			_ = Parallel.ForEach(readRanges, new ParallelOptions() { MaxDegreeOfParallelism = NumberOfParallelDownloads }, readRange =>
			{
				Log($"Start range {readRange.Start}/{readRange.End}");
				var thisIndex = readRanges.IndexOf(readRange);
				GenerateProgressBarsInPanels(readRange);


				try
				{
					using (var request = new HttpRequestMessage(HttpMethod.Get, fileUrl))
					{
						request.Headers.Range = new RangeHeaderValue(readRange.Start, readRange.End);
						using HttpResponseMessage httpWebResponse = client.Send(request, HttpCompletionOption.ResponseHeadersRead);
						httpWebResponse.EnsureSuccessStatusCode();
						string tempFilePath = Path.GetTempFileName();
						using (var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.Write))
						{
							using (Stream responseStream = httpWebResponse.Content.ReadAsStream())
							{
								Int64 iRunningByteTotal = 0;
								Int64 iSize = readRange.End - readRange.Start + 1;
								int iByteSize = 0;
								byte[] byteBuffer = new byte[81920];


								while (true)
								{
									using var readTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
									iByteSize = responseStream.ReadAsync(byteBuffer, 0, byteBuffer.Length, readTimeout.Token).GetAwaiter().GetResult();
									if (iByteSize == 0) break;

									fileStream.Write(byteBuffer, 0, iByteSize);
									iRunningByteTotal += iByteSize;

									double dIndex = (double)(iRunningByteTotal);
									double dTotal = iSize;
									double dProgressPercentage = (dIndex / dTotal);
									int iProgressPercentage = (int)(dProgressPercentage * 1000);

									LogProgress(readRange.Uuid, iProgressPercentage);
								}
								responseStream.Flush();
								responseStream.Close();
							}
							fileStream.Close();
							tempFilesDictionary.TryAdd((int)readRange.Start, tempFilePath);


						}
					}
				}
				catch (HttpRequestException wE)
				{

					LogProgressType(readRange.Uuid, 2);
					Log($"WebException:  {readRange.Start}, {wE.Message}");


				}
				catch (Exception ex)
				{
					LogProgressType(readRange.Uuid, 2);
					Log($"Error: {ex.Message}");
				}


			});
			return tempFilesDictionary;
		}

		void Log(string text)
		{
			TextBox1.Invoke(new Action(() =>
				TextBox1.AppendText($"{text}\n")));
		}

		void ClearProgressBars()
		{
			progressBarPanel.Invoke(new Action(() => progressBarPanel.Controls.Clear()));
		}
		void GenerateProgressBarsInPanels(Range range)
		{
			if (progressBarPanel.Controls.OfType<DownloadRow>().Where(x => x.Uuid == range.Uuid).Count() < 1)
			{
				DownloadRow dr = new DownloadRow
				{
					Dock = DockStyle.Top,
					FileSize = range.FileSize.ToString(),
					FileName = range.FileName,
					Uuid = range.Uuid,
					RangeStart = range.Start,
					RangeEnd = range.End
				};

				progressBarPanel.Invoke((MethodInvoker)delegate ()
				{
					progressBarPanel.Controls.Add(dr);
				});
			}



		}
		void LogProgress(string uuid, int procentage, int type = 1)
		{
			foreach (DownloadRow dw in progressBarPanel.Controls.OfType<DownloadRow>().Where(x => x.Uuid == uuid))
			{
				dw.UpdateProgressBar(procentage, type);
			}
		}
		void LogProgressType(string uuid, int type = 1)
		{
			foreach (DownloadRow dw in progressBarPanel.Controls.OfType<DownloadRow>().Where(x => x.Uuid == uuid))
			{
				dw.UpdateProgressBarColor(type);
			}

		}
	}
}

