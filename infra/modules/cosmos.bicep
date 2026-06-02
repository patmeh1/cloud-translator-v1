// cosmos.bicep — Cosmos DB for NoSQL (serverless) + database + containers
@description('Location for the Cosmos account.')
param location string

@description('Cosmos account name (3-44 chars, lowercase alphanumeric + hyphen, globally unique).')
@minLength(3)
@maxLength(44)
param name string

@description('Tags applied to all resources.')
param tags object = {}

@description('Database name.')
param databaseName string = 'cloudtranslator'

@description('Disable local (key-based) auth — MI-only.')
param disableLocalAuth bool = true

resource cosmos 'Microsoft.DocumentDB/databaseAccounts@2024-11-15' = {
  name: name
  location: location
  tags: tags
  kind: 'GlobalDocumentDB'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    databaseAccountOfferType: 'Standard'
    enableAutomaticFailover: false
    enableMultipleWriteLocations: false
    consistencyPolicy: {
      defaultConsistencyLevel: 'Session'
    }
    locations: [
      {
        locationName: location
        failoverPriority: 0
        isZoneRedundant: false
      }
    ]
    capabilities: [
      {
        name: 'EnableServerless'
      }
    ]
    publicNetworkAccess: 'Enabled'
    disableLocalAuth: disableLocalAuth
    minimalTlsVersion: 'Tls12'
  }
}

resource database 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases@2024-11-15' = {
  parent: cosmos
  name: databaseName
  properties: {
    resource: {
      id: databaseName
    }
  }
}

var containers = [
  { name: 'conversations', partitionKey: '/userId' }
  { name: 'runs', partitionKey: '/conversationId' }
  { name: 'feedback', partitionKey: '/runId' }
  { name: 'learned-patterns', partitionKey: '/sourceCloud' }
  { name: '_meta', partitionKey: '/sourceId' }
]

resource sqlContainers 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases/containers@2024-11-15' = [for c in containers: {
  parent: database
  name: c.name
  properties: {
    resource: {
      id: c.name
      partitionKey: {
        paths: [
          c.partitionKey
        ]
        kind: 'Hash'
      }
      indexingPolicy: {
        indexingMode: 'consistent'
        automatic: true
        includedPaths: [
          { path: '/*' }
        ]
        excludedPaths: [
          { path: '/"_etag"/?' }
        ]
      }
    }
  }
}]

output id string = cosmos.id
output name string = cosmos.name
output endpoint string = cosmos.properties.documentEndpoint
output databaseName string = database.name
