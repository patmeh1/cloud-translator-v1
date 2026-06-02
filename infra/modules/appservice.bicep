// appservice.bicep — Linux App Service Plan + Web App with system-assigned MI
@description('Location for the App Service Plan + App.')
param location string

@description('App Service Plan name.')
param planName string

@description('App Service (Web App) name (2-60 chars; globally unique DNS).')
param appName string

@description('Tags applied to all resources.')
param tags object = {}

@description('App Service Plan SKU (e.g. B2 dev, P1v3 prod).')
param sku string = 'B2'

@description('Linux .NET runtime stack — e.g. DOTNETCORE|9.0 or DOTNETCORE|10.0.')
param linuxFxVersion string = 'DOTNETCORE|9.0'

@description('Application settings — already-resolved key/value pairs (no Key Vault refs here).')
param appSettings object = {}

@description('Application Insights connection string (added as APPLICATIONINSIGHTS_CONNECTION_STRING).')
param appInsightsConnectionString string = ''

var defaultAppSettings = [
  {
    name: 'SCM_DO_BUILD_DURING_DEPLOYMENT'
    value: 'true'
  }
  {
    name: 'WEBSITE_RUN_FROM_PACKAGE'
    value: '1'
  }
  {
    name: 'ASPNETCORE_ENVIRONMENT'
    value: 'Production'
  }
]

var appInsightsSettings = empty(appInsightsConnectionString) ? [] : [
  {
    name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
    value: appInsightsConnectionString
  }
  {
    name: 'ApplicationInsightsAgent_EXTENSION_VERSION'
    value: '~3'
  }
  {
    name: 'XDT_MicrosoftApplicationInsights_Mode'
    value: 'Recommended'
  }
]

var userAppSettings = [for setting in items(appSettings): {
  name: setting.key
  value: setting.value
}]

var mergedAppSettings = concat(defaultAppSettings, appInsightsSettings, userAppSettings)

resource plan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: planName
  location: location
  tags: tags
  kind: 'linux'
  sku: {
    name: sku
  }
  properties: {
    reserved: true
    zoneRedundant: false
  }
}

resource app 'Microsoft.Web/sites@2024-04-01' = {
  name: appName
  location: location
  tags: tags
  kind: 'app,linux'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    clientAffinityEnabled: false
    publicNetworkAccess: 'Enabled'
    siteConfig: {
      linuxFxVersion: linuxFxVersion
      alwaysOn: false
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      http20Enabled: true
      healthCheckPath: '/health'
      appSettings: mergedAppSettings
    }
  }
}

output planId string = plan.id
output appId string = app.id
output appName string = app.name
output appHostname string = app.properties.defaultHostName
output principalId string = app.identity.principalId
