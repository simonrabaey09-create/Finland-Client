
using System.Threading.Tasks;
using CmlLib.Core.Auth;
using CmlLib.Core.Auth.Microsoft;

namespace Finland_Client
{
    public class MinecraftAuthService
    {
        private readonly JELoginHandler _loginHandler;

        public MSession? CurrentSession { get; private set; }

        public MinecraftAuthService()
        {
            // BuildDefault() uses CmlLib's normal authentication
            // system, including its authentication cache.
            _loginHandler = JELoginHandlerBuilder.BuildDefault();
        }

        public async Task<MSession?> LoginAsync()
        {
            try
            {
                // Authenticate() first attempts to use the cached
                // Microsoft authentication when available.
                MSession session =
                    await _loginHandler.Authenticate();

                CurrentSession = session;

                return session;
            }
            catch
            {
                CurrentSession = null;
                return null;
            }
        }

        public async Task<MSession?> LoginInteractivelyAsync()
        {
            try
            {
                MSession session =
                    await _loginHandler.AuthenticateInteractively();

                CurrentSession = session;

                return session;
            }
            catch
            {
                CurrentSession = null;
                return null;
            }
        }

        public MSession? GetSession()
        {
            return CurrentSession;
        }

        public void SetSession(MSession session)
        {
            CurrentSession = session;
        }
    }
}
