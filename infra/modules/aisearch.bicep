// aisearch.bicep — Azure AI Search service (Standard) with semantic ranker
@description('Location for the search service.')
param location string

@description('Search service name (2-60 chars, lowercase alphanumeric + hyphen; cannot start/end with hyphen).')
@minLength(2)
@maxLength(60)
param name string

@description('Tags applied to all resources.')
param tags object = {}

@description('SKU — standard for semantic ranker support.')
@allowed([
  'basic'
  'standard'
  'standard2'
  'standard3'
])
param sku string = 'standard'

@description('Number of replicas (1 for dev, 2+ for prod with SLA).')
@minValue(1)
@maxValue(12)
param replicaCount int = 1

@description('Number of partitions.')
@minValue(1)
@maxValue(12)
param partitionCount int = 1

@description('Disable local (admin/query key) auth.')
param disableLocalAuth bool = true

resource search 'Microsoft.Search/searchServices@2024-06-01-preview' = {
  name: name
  location: location
  tags: tags
  sku: {
    name: sku
  }
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    replicaCount: replicaCount
    partitionCount: partitionCount
    hostingMode: 'default'
    publicNetworkAccess: 'enabled'
    semanticSearch: 'standard'
    authOptions: disableLocalAuth ? null : {
      aadOrApiKey: {
        aadAuthFailureMode: 'http401WithBearerChallenge'
      }
    }
    disableLocalAuth: disableLocalAuth
    networkRuleSet: {
      ipRules: []
      bypass: 'AzureServices'
    }
  }
}

output id string = search.id
output name string = search.name
output endpoint string = 'https://${search.name}.search.windows.net'
output principalId string = search.identity.principalId
