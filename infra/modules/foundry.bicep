// foundry.bicep — Microsoft Foundry resource (AIServices) + project + model deployments
//
// References:
//   - Microsoft.CognitiveServices/accounts@2025-06-01 (AIServices kind)
//   - Microsoft.CognitiveServices/accounts/projects (Foundry project)
//   - Microsoft.CognitiveServices/accounts/deployments (model deployments)
//   - Microsoft.CognitiveServices/accounts/projects/capabilityHosts (hosted agents)

@description('Location for Foundry resource and project.')
param location string

@description('Foundry account name (2-64 chars, alphanumeric + hyphen).')
@minLength(2)
@maxLength(64)
param accountName string

@description('Foundry project name.')
@minLength(2)
@maxLength(64)
param projectName string

@description('Custom subdomain prefix — must be globally unique. Used for endpoint hostname.')
param customSubDomainName string = accountName

@description('Tags applied to all resources.')
param tags object = {}

@description('Disable local auth (key-based). MUST be true for MI-only access.')
param disableLocalAuth bool = true

@description('Enable hosted agents — provisions capabilityHosts/agents under the project.')
param enableHostedAgents bool = true

@description('Model deployments to create. Each entry: { name, model: { name, format, version }, sku: { name, capacity } }')
param deployments deploymentType[]

resource foundry 'Microsoft.CognitiveServices/accounts@2025-06-01' = {
  name: accountName
  location: location
  tags: tags
  sku: {
    name: 'S0'
  }
  kind: 'AIServices'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    allowProjectManagement: true
    customSubDomainName: customSubDomainName
    publicNetworkAccess: 'Enabled'
    disableLocalAuth: disableLocalAuth
    networkAcls: {
      defaultAction: 'Allow'
      virtualNetworkRules: []
      ipRules: []
    }
  }

  // Deploy model deployments serially (batchSize=1) to avoid Foundry quota race conditions
  @batchSize(1)
  resource modelDeployments 'deployments' = [for dep in deployments: {
    name: dep.name
    properties: {
      model: dep.model
    }
    sku: dep.sku
  }]

  resource project 'projects' = {
    name: projectName
    location: location
    identity: {
      type: 'SystemAssigned'
    }
    properties: {
      description: 'Cloud Translator Foundry project'
      displayName: projectName
    }
    dependsOn: [
      modelDeployments
    ]

    resource capabilityHost 'capabilityHosts@2025-10-01-preview' = if (enableHostedAgents) {
      name: 'agents'
      properties: {}
    }
  }
}

output accountId string = foundry.id
output accountName string = foundry.name
output accountPrincipalId string = foundry.identity.principalId
output accountEndpoint string = foundry.properties.endpoint
output projectId string = foundry::project.id
output projectName string = foundry::project.name
output projectPrincipalId string = foundry::project.identity.principalId
output projectEndpoint string = foundry::project.properties.endpoints['AI Foundry API']
output openAiEndpoint string = foundry.properties.endpoints['OpenAI Language Model Instance API']

@description('Deployment-name lookup so callers can build app settings without hard-coding.')
output deploymentNames object = reduce(deployments, {}, (acc, d) => union(acc, {
  '${d.name}': d.name
}))

@export()
type deploymentType = {
  @description('Deployment alias (used in app config as FOUNDRY__DEPLOYMENT_*).')
  name: string
  @description('Model reference.')
  model: {
    name: string
    format: string
    version: string
  }
  @description('SKU for the deployment.')
  sku: {
    name: string
    capacity: int
  }
}
