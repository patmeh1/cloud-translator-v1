// rbac.bicep — Centralized role assignments for the App Service Managed Identity
// Built-in role IDs reference:
// https://learn.microsoft.com/azure/role-based-access-control/built-in-roles
//
// Scoped to the resource group; per-resource scopes are derived from name lookups.

@description('Principal ID of the App Service managed identity.')
param appServicePrincipalId string

@description('Foundry account (Cognitive Services) name.')
param foundryAccountName string

@description('Search service name.')
param searchServiceName string

@description('Cosmos DB account name.')
param cosmosAccountName string

@description('Storage account name.')
param storageAccountName string

@description('Key Vault name.')
param keyVaultName string

@description('Optional: also grant the same Foundry/Search/Storage/KV reader roles to an admin/user principal for local dev (e.g. azd auth login user).')
param adminPrincipalId string = ''

@description('Principal type for adminPrincipalId.')
@allowed([
  'User'
  'Group'
  'ServicePrincipal'
])
param adminPrincipalType string = 'User'

// Built-in role definitions
var roles = {
  // Foundry / Cognitive Services
  azureAiUser:                      '53ca6127-db72-4b80-b1b0-d745d6d5456d' // Azure AI User
  azureAiInferenceDeploymentUser:   '3afb7f49-54cb-416e-8c09-6dc049efa503' // Azure AI Inference Deployment User
  // AI Search
  searchIndexDataReader:            '1407120a-92aa-4202-b7e9-c0e197c71c8f'
  searchIndexDataContributor:       '8ebe5a00-799e-43f5-93ac-243d3dce84a7'
  searchServiceContributor:         '7ca78c08-252a-4471-8644-bb5ff32d4ba0'
  // Cosmos NoSQL data plane (built-in role definition ID, scoped at account level)
  cosmosDbBuiltInDataContributor:   '00000000-0000-0000-0000-000000000002'
  // Storage
  storageBlobDataContributor:       'ba92f5b4-2d11-453d-a403-e96b0029c9fe'
  // Key Vault (RBAC mode)
  keyVaultSecretsUser:              '4633458b-17de-4321-86b8-1aae6efc2d56'
}

// ----- Foundry -----
resource foundry 'Microsoft.CognitiveServices/accounts@2025-06-01' existing = {
  name: foundryAccountName
}

resource appAzureAiUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: foundry
  name: guid(foundry.id, appServicePrincipalId, roles.azureAiUser)
  properties: {
    principalId: appServicePrincipalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', roles.azureAiUser)
  }
}

resource appAzureAiInference 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: foundry
  name: guid(foundry.id, appServicePrincipalId, roles.azureAiInferenceDeploymentUser)
  properties: {
    principalId: appServicePrincipalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', roles.azureAiInferenceDeploymentUser)
  }
}

// ----- AI Search -----
resource search 'Microsoft.Search/searchServices@2024-06-01-preview' existing = {
  name: searchServiceName
}

resource appSearchReader 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: search
  name: guid(search.id, appServicePrincipalId, roles.searchIndexDataReader)
  properties: {
    principalId: appServicePrincipalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', roles.searchIndexDataReader)
  }
}

resource appSearchContributor 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: search
  name: guid(search.id, appServicePrincipalId, roles.searchIndexDataContributor)
  properties: {
    principalId: appServicePrincipalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', roles.searchIndexDataContributor)
  }
}

// ----- Cosmos DB (data plane uses a different mechanism: sqlRoleAssignments) -----
resource cosmos 'Microsoft.DocumentDB/databaseAccounts@2024-11-15' existing = {
  name: cosmosAccountName
}

resource appCosmosDataContributor 'Microsoft.DocumentDB/databaseAccounts/sqlRoleAssignments@2024-11-15' = {
  parent: cosmos
  name: guid(cosmos.id, appServicePrincipalId, roles.cosmosDbBuiltInDataContributor)
  properties: {
    principalId: appServicePrincipalId
    roleDefinitionId: '${cosmos.id}/sqlRoleDefinitions/${roles.cosmosDbBuiltInDataContributor}'
    scope: cosmos.id
  }
}

// ----- Storage -----
resource storage 'Microsoft.Storage/storageAccounts@2024-01-01' existing = {
  name: storageAccountName
}

resource appStorageBlobContributor 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: storage
  name: guid(storage.id, appServicePrincipalId, roles.storageBlobDataContributor)
  properties: {
    principalId: appServicePrincipalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', roles.storageBlobDataContributor)
  }
}

// ----- Key Vault -----
resource keyVault 'Microsoft.KeyVault/vaults@2024-04-01-preview' existing = {
  name: keyVaultName
}

resource appKeyVaultSecretsUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: keyVault
  name: guid(keyVault.id, appServicePrincipalId, roles.keyVaultSecretsUser)
  properties: {
    principalId: appServicePrincipalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', roles.keyVaultSecretsUser)
  }
}

// ----- Admin (developer) parallel assignments for local dev -----
resource adminAzureAiUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (!empty(adminPrincipalId)) {
  scope: foundry
  name: guid(foundry.id, adminPrincipalId, roles.azureAiUser, 'admin')
  properties: {
    principalId: adminPrincipalId
    principalType: adminPrincipalType
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', roles.azureAiUser)
  }
}

resource adminSearchContributor 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (!empty(adminPrincipalId)) {
  scope: search
  name: guid(search.id, adminPrincipalId, roles.searchIndexDataContributor, 'admin')
  properties: {
    principalId: adminPrincipalId
    principalType: adminPrincipalType
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', roles.searchIndexDataContributor)
  }
}

resource adminCosmosDataContributor 'Microsoft.DocumentDB/databaseAccounts/sqlRoleAssignments@2024-11-15' = if (!empty(adminPrincipalId)) {
  parent: cosmos
  name: guid(cosmos.id, adminPrincipalId, roles.cosmosDbBuiltInDataContributor, 'admin')
  properties: {
    principalId: adminPrincipalId
    roleDefinitionId: '${cosmos.id}/sqlRoleDefinitions/${roles.cosmosDbBuiltInDataContributor}'
    scope: cosmos.id
  }
}

resource adminStorageBlobContributor 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (!empty(adminPrincipalId)) {
  scope: storage
  name: guid(storage.id, adminPrincipalId, roles.storageBlobDataContributor, 'admin')
  properties: {
    principalId: adminPrincipalId
    principalType: adminPrincipalType
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', roles.storageBlobDataContributor)
  }
}
