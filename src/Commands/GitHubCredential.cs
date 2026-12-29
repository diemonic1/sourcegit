using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SourceGit.Commands
{
    /// <summary>
    ///     Manages GitHub accounts with Git Credential Manager, which is shipped with Git for Windows.
    /// </summary>
    public class GitHubCredential : Command
    {
        public GitHubCredential()
        {
            WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            Editor = EditorType.None;
        }

        public async Task<List<string>> ListAsync()
        {
            var rs = await RunAsync("credential-manager github list", null, CancellationToken.None).ConfigureAwait(false);
            var logins = new List<string>();
            if (!rs.IsSuccess)
                return logins;

            foreach (var line in rs.StdOut.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                // These are placeholders used by scripts together with a token.
                if (line is not "oauth2" and not "x-access-token" and not "x-oauth-basic")
                    logins.Add(line);
            }

            return logins;
        }

        public Task<Result> LoginWithBrowserAsync(CancellationToken token)
        {
            return RunAsync("credential-manager github login --browser", null, token);
        }

        /// <summary>
        ///     The secret is passed by standard input, so it is not visible in the command line.
        /// </summary>
        public Task<Result> StoreAsync(string login, string secret)
        {
            var input = $"protocol=https\nhost=github.com\nusername={login}\npassword={secret}\n\n";
            return RunAsync("credential approve", input, CancellationToken.None);
        }

        /// <summary>
        ///     Gets the token of the given account, or of the default one if the login is null. May ask to sign in, as `git push` does.
        /// </summary>
        public Task<string> GetSecretAsync(string login, CancellationToken token)
        {
            return FillAsync(string.Empty, login, token);
        }

        /// <summary>
        ///     Gets the token without any windows, for background tasks. Returns null if the account is not signed in.
        /// </summary>
        public Task<string> GetSecretSilentlyAsync(string login, CancellationToken token)
        {
            _isSilent = true;
            return FillAsync("-c core.askPass= ", login, token);
        }

        private async Task<string> FillAsync(string options, string login, CancellationToken token)
        {
            var username = string.IsNullOrEmpty(login) ? string.Empty : $"username={login}\n";
            var rs = await RunAsync($"{options}credential fill", $"protocol=https\nhost=github.com\n{username}\n", token).ConfigureAwait(false);
            if (!rs.IsSuccess)
                return null;

            foreach (var line in rs.StdOut.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
            {
                if (line.StartsWith("password=", StringComparison.Ordinal))
                    return line.Substring(9);
            }

            return null;
        }

        public Task<Result> LogoutAsync(string login)
        {
            return RunAsync($"credential-manager github logout {login.Quoted()}", null, CancellationToken.None);
        }

        private async Task<Result> RunAsync(string args, string input, CancellationToken token)
        {
            Args = args;

            var start = CreateGitStartInfo(true);
            start.RedirectStandardInput = true;
            start.StandardInputEncoding = new UTF8Encoding(false);

            if (_isSilent)
            {
                start.Environment["GCM_INTERACTIVE"] = "never";
                start.Environment["GIT_TERMINAL_PROMPT"] = "0";
                start.Environment.Remove("GIT_ASKPASS");
                start.Environment.Remove("SSH_ASKPASS");
            }

            using var proc = new Process() { StartInfo = start };
            try
            {
                proc.Start();

                if (input != null)
                    await proc.StandardInput.WriteAsync(input).ConfigureAwait(false);
                proc.StandardInput.Close();

                var stdout = proc.StandardOutput.ReadToEndAsync(token);
                var stderr = proc.StandardError.ReadToEndAsync(token);
                await Task.WhenAll(stdout, stderr, proc.WaitForExitAsync(token)).ConfigureAwait(false);

                return new Result
                {
                    IsSuccess = proc.ExitCode == 0,
                    StdOut = stdout.Result,
                    StdErr = stderr.Result.Trim(),
                };
            }
            catch (OperationCanceledException)
            {
                try
                {
                    proc.Kill(true);
                }
                catch
                {
                    // The process has already exited.
                }

                return Result.Failed(string.Empty);
            }
            catch (Exception e)
            {
                return Result.Failed(e.Message);
            }
        }

        private bool _isSilent = false;
    }
}
