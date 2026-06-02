// staticwebapp.bicep — Azure Static Web App for the Next.js frontend
@description('Location for the Static Web App (limited regions). Use westeurope when primary region is swedencentral, centralus when primary is canadacentral.')
@allowed([
  'westus2'
  'centralus'
  'eastus2'
  'westeurope'
  'eastasia'
])
param location string = 'westeurope'

@description('Static Web App name.')
param name string

@description('Tags applied to all resources.')
param tags object = {}

@description('SKU — Free for hackathon/dev, Standard for prod features (auth, custom auth, private endpoints).')
@allowed([
  'Free'
  'Standard'
])
param sku string = 'Free'

resource staticWebApp 'Microsoft.Web/staticSites@2024-04-01' = {
  name: name
  location: location
  tags: tags
  sku: {
    name: sku
    tier: sku
  }
  properties: {
    allowConfigFileUpdates: true
    enterpriseGradeCdnStatus: 'Disabled'
  }
}

output id string = staticWebApp.id
output name string = staticWebApp.name
output hostname string = staticWebApp.properties.defaultHostname
