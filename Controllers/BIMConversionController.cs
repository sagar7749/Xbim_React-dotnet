using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Xbim.Common.Geometry;
using Xbim.Ifc;
using Xbim.ModelGeometry.Scene;

namespace CreateWexBIM.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BIMConversionController : ControllerBase
    {
        // Upload limit for the public demo: Azure free tier has little memory/CPU,
        // and IIS rejects bodies over ~28.6 MB by default anyway
        private const long MaxUploadBytes = 25L * 1024 * 1024;

        private readonly ILogger<BIMConversionController> _logger;

        public BIMConversionController(ILogger<BIMConversionController> logger)
        {
            _logger = logger;
        }

        public class ApiResponse
        {
            public int Status { get; set; }
            public string Message { get; set; } = string.Empty;
        }

        // GET api/bimconversion/health — quick check that the API is up
        [HttpGet("health")]
        public IActionResult Health() => Ok(new ApiResponse { Status = 200, Message = "ok" });

        // POST api/bimconversion/convert — upload an .ifc file, get the .wexbim file back.
        // Stateless: nothing is kept on the server after the response is sent.
        [HttpPost("convert")]
        [RequestSizeLimit(MaxUploadBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
        public async Task<IActionResult> ConvertToWexBim(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new ApiResponse { Status = 400, Message = "No file uploaded." });

            if (!string.Equals(Path.GetExtension(file.FileName), ".ifc", StringComparison.OrdinalIgnoreCase))
                return BadRequest(new ApiResponse { Status = 400, Message = "Only .ifc files are supported." });

            string workDir = Path.Combine(Path.GetTempPath(), "xbim-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(workDir);
            string ifcPath = Path.Combine(workDir, "model.ifc");
            string wexBimPath = Path.Combine(workDir, "model.wexbim");

            try
            {
                using (var stream = new FileStream(ifcPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    await file.CopyToAsync(stream);
                }

                _logger.LogInformation("Converting {Name} ({SizeMb:N2} MB)", file.FileName, file.Length / 1e6);
                var stopwatch = Stopwatch.StartNew();

                using (var model = IfcStore.Open(ifcPath, null, -1))
                {
                    try
                    {
                        var context = new Xbim3DModelContext(model);
                        context.CreateContext();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "3D context creation failed");
                        return StatusCode(500, new ApiResponse { Status = 500, Message = "Failed to create 3D context: " + ex.GetBaseException().Message });
                    }

                    IVector3D? translation = null;
                    using (var wexBimFile = System.IO.File.Create(wexBimPath))
                    using (var writer = new BinaryWriter(wexBimFile))
                    {
                        model.SaveAsWexBim(writer, null, translation);
                    }
                }

                stopwatch.Stop();
                _logger.LogInformation("Converted in {Seconds:N2}s", stopwatch.ElapsedMilliseconds / 1e3);

                byte[] bytes = await System.IO.File.ReadAllBytesAsync(wexBimPath);
                string downloadName = Path.GetFileNameWithoutExtension(file.FileName) + ".wexbim";
                return File(bytes, "application/octet-stream", downloadName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Conversion failed");
                return StatusCode(500, new ApiResponse { Status = 500, Message = "Conversion failed: " + ex.Message });
            }
            finally
            {
                try { Directory.Delete(workDir, true); }
                catch (Exception ex) { _logger.LogWarning(ex, "Could not delete {Dir}", workDir); }
            }
        }
    }
}
