$ErrorActionPreference = "Stop"

dotnet restore .\TallyPrimeAiAssistant.sln
dotnet build .\TallyPrimeAiAssistant.sln -c Release --no-restore
dotnet test .\TallyPrimeAiAssistant.sln -c Release --no-build
