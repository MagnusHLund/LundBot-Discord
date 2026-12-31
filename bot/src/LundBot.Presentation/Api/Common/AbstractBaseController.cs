using Microsoft.AspNetCore.Mvc;

namespace LundBot.Presentation.Api.Common
{
    public abstract class AbstractBaseController : ControllerBase
    {
        public AbstractBaseController() { }

        protected async Task<byte[]> ReadBodyAsync(int maxBodyBytes)
        {
            await using MemoryStream memoryStream = new MemoryStream();
            byte[] buffer = new byte[81_920];
            while (memoryStream.Length <= maxBodyBytes)
            {
                int remainingThroughLimit = maxBodyBytes + 1 - (int)memoryStream.Length;
                int bytesRead = await Request.Body.ReadAsync(
                    buffer.AsMemory(0, Math.Min(buffer.Length, remainingThroughLimit)),
                    HttpContext.RequestAborted
                );

                if (bytesRead == 0)
                {
                    break;
                }

                await memoryStream.WriteAsync(buffer.AsMemory(0, bytesRead), HttpContext.RequestAborted);
            }
            return memoryStream.ToArray();
        }
    }
}
