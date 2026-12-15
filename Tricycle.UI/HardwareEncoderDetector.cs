using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Tricycle.Diagnostics;
using Tricycle.Media.FFmpeg.Encoding;

namespace Tricycle.UI
{
    /// <summary>
    /// Detects the video encoders provided by the local ffmpeg build.
    /// </summary>
    public interface IHardwareEncoderDetector
    {
        /// <summary>
        /// Runs <c>ffmpeg -encoders</c> and parses the result.
        /// </summary>
        /// <returns>
        /// The available encoders, or null when the ffmpeg build could not be queried.
        /// </returns>
        Task<EncoderSupport> DetectAsync();
    }

    /// <summary>
    /// Runs <c>ffmpeg -encoders</c> through <see cref="IProcessRunner"/> and parses the
    /// output with <see cref="EncoderSupport.Parse"/>. The successful result is cached
    /// because the encoder list cannot change while the app is running.
    /// </summary>
    public class FfmpegHardwareEncoderDetector : IHardwareEncoderDetector
    {
        static readonly TimeSpan TIMEOUT = TimeSpan.FromSeconds(30);

        readonly string _ffmpegFileName;
        readonly IProcessRunner _processRunner;

        EncoderSupport _result;
        bool _hasResult;

        public FfmpegHardwareEncoderDetector(string ffmpegFileName, IProcessRunner processRunner)
        {
            _ffmpegFileName = ffmpegFileName;
            _processRunner = processRunner;
        }

        public async Task<EncoderSupport> DetectAsync()
        {
            if (_hasResult)
            {
                return _result;
            }

            if (string.IsNullOrWhiteSpace(_ffmpegFileName) || (_processRunner == null))
            {
                return null;
            }

            try
            {
                // ConfigureAwait(false) is required: the WPF host calls this
                // synchronously while starting up (blocking the UI thread), so
                // resuming on the UI synchronization context would deadlock.
                var processResult = await _processRunner
                    .Run(_ffmpegFileName, "-hide_banner -encoders", TIMEOUT)
                    .ConfigureAwait(false);

                // ffmpeg prints the encoder list on stdout, but some builds use stderr.
                string output = string.Concat(processResult?.OutputData, "\n", processResult?.ErrorData);

                if (string.IsNullOrWhiteSpace(output))
                {
                    return null;
                }

                _result = EncoderSupport.Parse(output);
                _hasResult = true;

                return _result;
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"Failed to detect the available encoders: {ex.Message}");
                Debug.WriteLine(ex.StackTrace);

                return null;
            }
        }
    }
}
