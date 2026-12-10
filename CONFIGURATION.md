# Configuration

The API reads these settings through the standard .NET configuration providers:

- `ConnectionStrings:DefaultConnection`
- `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience`, and `Jwt:ExpireHours`

For local development, place these values in `CloudComBook/appsettings.Local.json`.
That file is ignored by Git and excluded from publish output. Web reads `ApiBaseUrl`
from its normal appsettings or environment configuration.

For a server, provide the API settings through the service environment or an
untracked server-side configuration file. Environment variable names use double
underscores, for example `ConnectionStrings__DefaultConnection` and `Jwt__Key`.
Set `ASPNETCORE_ENVIRONMENT=Production` for the deployed API so local settings
are never loaded. Web's server address is configured with `ApiBaseUrl`.

## Publishing Web from Visual Studio

For the Web project, select the `UbuntuWsl` profile. It publishes to
`CloudComBook.Web/bin/Release/net8.0/publish/UbuntuWsl` and updates
`/var/www/myapp` in the local WSL distribution named `Ubuntu`.

For the API project, select the `UbuntuWslApi` profile. It publishes to
`CloudComBook/bin/Release/net8.0/publish/UbuntuWslApi` and updates
`/var/www/myapi`. It preserves the `DocTemplates` folder because uploaded Word
templates live there.

Both profiles omit `appsettings*.json` from publish output and remote sync,
preserving the server's settings.

The shared deployment script runs as WSL root, keeps a timestamped backup beside
the deployed application, and restores the previous files if the service does
not restart successfully. Ubuntu must have `rsync`, systemd, and the corresponding
`myapp` or `myapi` service configured. Change the distribution, path, or service
in the publish profile if the local server uses different values.

Credentials previously present in tracked configuration files may remain in Git
history. Replace any production database password and JWT signing key that were
committed, then remove the old values from repository history before sharing it.
