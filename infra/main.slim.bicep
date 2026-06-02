// main.slim.bicep — Hackathon-demo slim infra for Cloud Translator
//
// What this provisions (and nothing else):
//   - Resource group
//   - Log Analytics + Application Insights
//   - Linux App Service Plan (B1) + App Service (.NET 10, system-assigned MI)
//   - Static Web App (Free)
//
// Deliberately omitted vs main.bicep:
//   - Microsoft Foundry / OpenAI deployments (the stub orchestrator handles
//     mapping/Mermaid in-process; Foundry is wired in Phase 1.1+).
//   - Azure AI Search (no vector/semantic queries yet).
//   - Cosmos DB (in-memory run store for the demo).
//   - Key Vault + Storage (no secrets, no diagram blobs persisted yet).
//   - RBAC module (only App Service MI needs identity, and it has no scoped
//     data-plane targets in this build).
//
// Cost ceiling: ~$15-30/mo idle. `azd down` tears it back to zero.

targetScope = 'subscription'

// ====== Parameters ======

@description('azd environment name (e.g. demo, hack). Drives resource naming.')
@minLength(1)
@maxLength(32)
param environmentName string

@description('Primary Azure region for App Service + Log Analytics + App Insights.')
param location string = 'swedencentral'

@description('Object ID of the signed-in user/principal (azd sets AZURE_PRINCIPAL_ID). Unused in slim infra but kept so azd parameter binding stays happy.')
param principalId string = ''

@description('Static Web App location (restricted region set). Pair westeurope with swedencentral, centralus with canadacentral, etc.')
@allowed([
  'westus2'
  'centralus'
  'eastus2'
  'westeurope'
  'eastasia'
])
param staticWebAppLocation string = 'westeurope'

@description('App Service Plan SKU. B1 is the cheapest paid tier with Always On.')
param appServicePlanSku string = 'B1'

@description('Linux runtime for the API App Service. .NET 10 is GA on Linux App Service.')
param apiLinuxFxVersion string = 'DOTNETCORE|10.0'

// ====== Naming ======

var resourceToken = take(toLower(uniqueString(subscription().id, environmentName, location)), 10)
var abbrs = loadJsonContent('./abbreviations.json')

var resourceGroupName = '${abbrs.resourceGroup}-cloudtranslator-${environmentName}'
var namePrefix = 'cloudtr-${environmentName}-${resourceToken}'

var tags = {
  'azd-env-name': environmentName
  workload: 'cloud-translator'
  env: environmentName
  topology: 'slim'
}

var appServicePlanName = '${abbrs.appServicePlan}-cloudtr-${environmentName}-${resourceToken}'
var appServiceName = take('${abbrs.appService}-cloudtr-${environmentName}-${resourceToken}', 60)
var staticWebAppName = take('${abbrs.staticWebApp}-cloudtr-${environmentName}-${resourceToken}', 60)

// principalId is reserved for future RBAC plumbing — touch the value so the
// linter doesn't complain about an unused parameter on slim deploys.
var _principalIdAck = empty(principalId) ? 'no-admin-principal' : principalId

// ====== Resource group ======

resource rg 'Microsoft.Resources/resourceGroups@2024-03-01' = {
  name: resourceGroupName
  location: location
  tags: union(tags, { principalIdAck: _principalIdAck })
}

// ====== Modules ======

module monitoring 'modules/monitoring.bicep' = {
  scope: rg
  name: 'monitoring'
  params: {
    location: location
    namePrefix: namePrefix
    tags: tags
  }
}

// Provision the Static Web App first so its hostname is available to the
// App Service CORS allow-list as an app setting.
module staticWebApp 'modules/staticwebapp.bicep' = {
  scope: rg
  name: 'staticwebapp'
  params: {
    location: staticWebAppLocation
    name: staticWebAppName
    tags: union(tags, { 'azd-service-name': 'web' })
  }
}

module appService 'modules/appservice.bicep' = {
  scope: rg
  name: 'appservice'
  params: {
    location: location
    planName: appServicePlanName
    appName: appServiceName
    tags: union(tags, { 'azd-service-name': 'api' })
    sku: appServicePlanSku
    linuxFxVersion: apiLinuxFxVersion
    appInsightsConnectionString: monitoring.outputs.appInsightsConnectionString
    appSettings: {
      // CORS allow-list consumed by Program.cs (Cors:AllowedOrigins:0).
      Cors__AllowedOrigins__0: 'https://${staticWebApp.outputs.hostname}'
    }
  }
}

// ====== Outputs (consumed by azd + post-deploy hooks) ======

output AZURE_LOCATION string = location
output AZURE_TENANT_ID string = subscription().tenantId
output AZURE_RESOURCE_GROUP string = rg.name

output AZURE_APP_SERVICE_NAME string = appService.outputs.appName
output API_BASE_URL string = 'https://${appService.outputs.appHostname}'

output AZURE_STATIC_WEB_APP_NAME string = staticWebApp.outputs.name
output WEB_BASE_URL string = 'https://${staticWebApp.outputs.hostname}'

output APPLICATIONINSIGHTS_CONNECTION_STRING string = monitoring.outputs.appInsightsConnectionString
