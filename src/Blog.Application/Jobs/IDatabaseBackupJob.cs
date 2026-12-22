using Blog.Application.Jobs.Base;
using Hangfire;

namespace Blog.Application.Jobs;

[DisableConcurrentExecution(timeoutInSeconds: 10 * 60)]
public interface IDatabaseBackupJob : IBlogJob
{
}