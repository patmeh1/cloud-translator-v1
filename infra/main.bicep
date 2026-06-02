// main.bicep — Subscription-scope orchestration for Azure Cloud Translator
//
// What this provisions:
//   - Resource group
//   - Log Analytics + Application Insights
//   - Key Vault (RBAC mode)
//   - Storage Account (blobs for diagrams + run-artifacts)
//   - Microsoft Foundry account (AIServices) + project + model deployments
//     (gpt-4.1, gpt-4.1-mini, text-embedding-3-large) + capability host for hosted agents
//   - Azure AI Search (Standard, semantic ranker)
//   - Cosmos DB for NoSQL (serverless) + database + containers
//   - Linux App Service Plan + App Service (system-assigned MI) for the .NET API
//   - Static Web App for the Next.js frontend
//   - RBAC role assignments (App Service MI gets least-privilege data plane access
//     to Foundry, Search, Cosmos, Storage, Key Vault; optional admin parallel set
//     for local dev)
//   - Diagnostic settings on every resource → Log Analytics

targetScope = 'subscription'

// ====== Parameters ======

@description('azd environment name (e.g. dev, staging, prod). Drives resource naming.')
@minLength(1)
@maxLength(32)
param environmentName string

@description('Primary Azure region. Recommended: swedencentral (default) or canadacentral for strong Foundry/OpenAI capacity. Static Web Apps are not available in these regions — see staticWebAppLocation.')
param location string = 'swedencentral'

@description('Object ID of the signed-in user/principal (azd sets AZURE_PRINCIPAL_ID). Empty skips admin role assignments.')
param principalId string = ''

@description('Principal type for principalId.')
@allowed([
  'User'
  'Group'
  'ServicePrincipal'
])
param principalType string = 'User'

@description('Static Web App location (restricted region set). Pair westeurope with swedencentral, centralus with canadacentral.')
@allowed([
  'westus2'
  'centralus'
  'eastus2'
  'westeurope'
  'eastasia'
])
param staticWebAppLocation string = 'westeurope'

@description('App Service Plan SKU. B2 for dev, P1v3 for prod.')
param appServicePlanSku string = 'B2'

@description('Linux runtime for the API App Service.')
param apiLinuxFxVersion string = 'DOTNETCORE|9.0'

@description('Model deployments for Foundry. Default is the Cloud Translator agent topology.')
param foundryDeployments array = [
  {
    name: 'gpt-4.1'
    model: { name: 'gpt-4.1', format: 'OpenAI', version: '2025-04-14' }
    sku: { name: 'GlobalStandard', capacity: 50 }
  }
  {
    name: 'gpt-4.1-mini'
    model: { name: 'gpt-4.1-mini', format: 'OpenAI', version: '2025-04-14' }
    sku: { name: 'GlobalStandard', capacity: 50 }
  }
  {
    name: 'text-embedding-3-large'
    model: { name: 'text-embedding-3-large', format: 'OpenAI', version: '1' }
    sku: { name: 'Standard', capacity: 50 }
  }
]

// ====== Naming ======

var resourceToken = take(toLower(uniqueString(subscription().id, environmentName, location)), 10)
var abbrs = loadJsonContent('./abbreviations.json')

var resourceGroupName = '${abbrs.resourceGroup}-cloudtranslator-${environmentName}'
var namePrefix = 'cloudtr-${environmentName}-${resourceToken}'

var tags = {
  'azd-env-name': environmentName
  workload: 'cloud-translator'
  env: environmentName
}

// Hard length limits per resource family:
var storageAccountName = take(toLower('${abbrs.storageAccount}cloudtr${environmentName}${resourceToken}'), 24)
var keyVaultName = take('${abbrs.keyVault}-ct-${environmentName}-${resourceToken}', 24)
var cosmosAccountName = take(toLower('${abbrs.cosmosDbAccount}-cloudtr-${environmentName}-${resourceToken}'), 44)
var searchServiceName = take(toLower('${abbrs.searchService}-cloudtr-${environmentName}-${resourceToken}'), 60)
var foundryAccountName = take('${abbrs.cognitiveServices}-cloudtr-${environmentName}-${resourceToken}', 64)
var foundryProjectName = 'proj-cloudtr-${environmentName}'
var foundrySubDomain = take(toLower('cloudtr-${environmentName}-${resourceToken}'), 60)
var appServicePlanName = '${abbrs.appServicePlan}-cloudtr-${environmentName}-${resourceToken}'
var appServiceName = take('${abbrs.appService}-cloudtr-${environmentName}-${resourceToken}', 60)
var staticWebAppName = take('${abbrs.staticWebApp}-cloudtr-${environmentName}-${resourceToken}', 60)

// ====== Resource group ======

resource rg 'Microsoft.Resources/resourceGroups@2024-03-01' = {
  name: resourceGroupName
  location: location
  tags: tags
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

module keyVault 'modules/keyvault.bicep' = {
  scope: rg
  name: 'keyVault'
  params: {
    location: location
    name: keyVaultName
    tags: tags
    adminPrincipalId: principalId
  }
}

module storage 'modules/storage.bicep' = {
  scope: rg
  name: 'storage'
  params: {
    location: location
    name: storageAccountName
    tags: tags
  }
}

module foundry 'modules/foundry.bicep' = {
  scope: rg
  name: 'foundry'
  params: {
    location: location
    accountName: foundryAccountName
    projectName: foundryProjectName
    customSubDomainName: foundrySubDomain
    tags: tags
    deployments: foundryDeployments
  }
}

module search 'modules/aisearch.bicep' = {
  scope: rg
  name: 'aisearch'
  params: {
    location: location
    name: searchServiceName
    tags: tags
  }
}

module cosmos 'modules/cosmos.bicep' = {
  scope: rg
  name: 'cosmos'
  params: {
    location: location
    name: cosmosAccountName
    tags: tags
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
      FOUNDRY__PROJECT_ENDPOINT: foundry.outputs.projectEndpoint
      FOUNDRY__ACCOUNT_ENDPOINT: foundry.outputs.accountEndpoint
      FOUNDRY__DEPLOYMENT_CHAT: 'gpt-4.1'
      FOUNDRY__DEPLOYMENT_CHAT_MINI: 'gpt-4.1-mini'
      FOUNDRY__DEPLOYMENT_EMBEDDING: 'text-embedding-3-large'
      AISEARCH__ENDPOINT: search.outputs.endpoint
      COSMOS__ENDPOINT: cosmos.outputs.endpoint
      COSMOS__DATABASE: cosmos.outputs.databaseName
      STORAGE__BLOB_ENDPOINT: storage.outputs.primaryBlobEndpoint
      KEYVAULT__URI: keyVault.outputs.uri
    }
  }
}

module staticWebApp 'modules/staticwebapp.bicep' = {
  scope: rg
  name: 'staticwebapp'
  params: {
    location: staticWebAppLocation
    name: staticWebAppName
    tags: union(tags, { 'azd-service-name': 'web' })
  }
}

module rbac 'modules/rbac.bicep' = {
  scope: rg
  name: 'rbac'
  params: {
    appServicePrincipalId: appService.outputs.principalId
    foundryAccountName: foundry.outputs.accountName
    searchServiceName: search.outputs.name
    cosmosAccountName: cosmos.outputs.name
    storageAccountName: storage.outputs.name
    keyVaultName: keyVault.outputs.name
    adminPrincipalId: principalId
    adminPrincipalType: principalType
  }
}

module diagnostics 'modules/diagnostics.bicep' = {
  scope: rg
  name: 'diagnostics'
  params: {
    logAnalyticsWorkspaceId: monitoring.outputs.logAnalyticsId
    foundryAccountName: foundry.outputs.accountName
    searchServiceName: search.outputs.name
    cosmosAccountName: cosmos.outputs.name
    storageAccountName: storage.outputs.name
    appServiceName: appService.outputs.appName
    keyVaultName: keyVault.outputs.name
  }
  dependsOn: [
    rbac
  ]
}

// ====== Outputs (consumed by azd + CI) ======

output AZURE_LOCATION string = location
output AZURE_TENANT_ID string = subscription().tenantId
output AZURE_RESOURCE_GROUP string = rg.name

output AZURE_FOUNDRY_ACCOUNT_NAME string = foundry.outputs.accountName
output AZURE_FOUNDRY_PROJECT_NAME string = foundry.outputs.projectName
output AZURE_FOUNDRY_PROJECT_ENDPOINT string = foundry.outputs.projectEndpoint
output AZURE_FOUNDRY_ACCOUNT_ENDPOINT string = foundry.outputs.accountEndpoint
output AZURE_OPENAI_ENDPOINT string = foundry.outputs.openAiEndpoint

output AZURE_SEARCH_NAME string = search.outputs.name
output AZURE_SEARCH_ENDPOINT string = search.outputs.endpoint

output AZURE_COSMOS_NAME string = cosmos.outputs.name
output AZURE_COSMOS_ENDPOINT string = cosmos.outputs.endpoint
output AZURE_COSMOS_DATABASE string = cosmos.outputs.databaseName

output AZURE_STORAGE_NAME string = storage.outputs.name
output AZURE_STORAGE_BLOB_ENDPOINT string = storage.outputs.primaryBlobEndpoint

output AZURE_KEY_VAULT_NAME string = keyVault.outputs.name
output AZURE_KEY_VAULT_URI string = keyVault.outputs.uri

output AZURE_APP_SERVICE_NAME string = appService.outputs.appName
output API_BASE_URL string = 'https://${appService.outputs.appHostname}'

output AZURE_STATIC_WEB_APP_NAME string = staticWebApp.outputs.name
output WEB_BASE_URL string = 'https://${staticWebApp.outputs.hostname}'

output APPLICATIONINSIGHTS_CONNECTION_STRING string = monitoring.outputs.appInsightsConnectionString
