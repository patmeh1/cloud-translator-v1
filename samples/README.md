# Sample inputs for Cloud Translator

Realistic AWS and GCP architectures you can drop into the [Translate](../web/app/translate/page.tsx) page to exercise the agent pipeline end-to-end. Each sample has:

- **A real IaC file** (Terraform or Kubernetes YAML) — what an architect would paste in.
- **A prose description** of the same architecture — what someone would type if they didn't have the IaC handy.
- An entry in [web/app/_data/samples.ts](../web/app/_data/samples.ts) so the UI's "Load sample" picker can populate the form.

The IaC here is intentionally compact (single file, no modules) so the Intake agent has a clean grammar to parse without first having to resolve a large module graph. Phase 1 will add multi-file samples once the source-cloud specialists support module flattening.

| Sample | Source cloud | File | Mock run id |
|---|---|---|---|
| 3-tier web app | AWS | [aws/3-tier-webapp.tf](aws/3-tier-webapp.tf) | `run_01HXYZ7K3M2QA8` |
| Serverless API | AWS | [aws/serverless-api.tf](aws/serverless-api.tf) | `run_01HXX8N4Q9L7DM` |
| Streaming data pipeline | GCP | [gcp/data-pipeline.tf](gcp/data-pipeline.tf) | `run_01HXY9P3R7K2BC` |
| GKE microservice | GCP | [gcp/gke-cluster.yaml](gcp/gke-cluster.yaml) | `run_01HXV2C7B6F3GH` |

## How they're used

1. **As demo content on the Translate page.** The "Load sample" dropdown reads from `web/app/_data/samples.ts` (which inlines the prose form so the UI works without a fetch). Click a sample → the form is populated with the right source cloud, region, and prose. The user can submit or edit first.
2. **As regression fixtures (Phase 1).** Each `.tf` / `.yaml` file becomes a test input for the Intake → Source-Cloud Specialist → Mapping → Azure-Specialist chain. The expected Azure mapping is pinned in the corresponding mock run.
3. **As eval data (Phase 2).** When we wire continuous evaluation through Foundry, these become the seed of the eval dataset (`azureml://datasets/cloud-translator/eval/v1`).
