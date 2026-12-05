# Ask Athera — running a self-hosted model

What was actually run and measured is marked **measured**. Everything else is configuration that follows the vendors' documentation and has **not been run here**.

## What the assistant needs
An OpenAI-compatible chat-completions endpoint that we host, serving one model that supports tool calling and image input. The service refuses a model host that is not `localhost`, a loopback or private IP address, or listed in `ATHERA_ASSISTANT_MODEL_HOST_ALLOWLIST`. No hosted model API may be used (`ATH-CR-018`).

## Development Mac (measured: Apple M2, 16 GB, Ollama 0.40.21, `qwen3.5:9b`)
```sh
brew install ollama
OLLAMA_HOST=127.0.0.1:11434 OLLAMA_CONTEXT_LENGTH=16384 ollama serve     # loopback only
ollama pull qwen3.5:9b                                                    # 7.6 GB

ATHERA_ASSISTANT_MODEL_BASE_URL=http://127.0.0.1:11434/v1 \
ATHERA_ASSISTANT_MODEL_NAME=qwen3.5:9b \
scripts/dev/up.sh
```
- **Set the context length.** Ollama's default for this model was 4,096 tokens, which is smaller than a question run's prompt once the full tool list is offered. The runs recorded for S45 used 16,384.
- Leave `ATHERA_ASSISTANT_MODEL_REASONING_EFFORT` unset for questions: with the model's thinking off, answers were faster and wrong more often (S43 record). Document reading and the wording for an attached file always run with thinking off; that is fixed in the service because with thinking on the model returned nothing (S44 record).
- Speed on this machine: roughly one to two and a half minutes per question, about one minute per one-page document. That is a property of the laptop, not a forecast for a server.
- Without any model: `cd services/assistant && uv run python -m devtools.fake_model --port 5320` and point the two variables at `http://127.0.0.1:5320/v1` / `fake-model`. It proves the path, not answers.

## Settings (`ATHERA_ASSISTANT_*`)
| Variable | Meaning | Default |
|---|---|---|
| `SERVICE_KEY` | Shared key between API and service, at least 32 characters. `scripts/dev/up.sh` generates one per start | none |
| `API_BASE_URL` | Where the service reads from | `http://127.0.0.1:5200` |
| `MODEL_BASE_URL`, `MODEL_NAME`, `MODEL_API_KEY` | The model endpoint | required, required, `unused` |
| `MODEL_HOST_ALLOWLIST` | Extra host names allowed for the model | empty |
| `MODEL_REASONING_EFFORT` | `none`, `low`, `medium`, `high`; unset = the model's default | unset |
| `OCR_MODEL_BASE_URL`, `OCR_MODEL_NAME` | Optional separate OCR model for scanned pages (both or neither) | unset |
| `MAX_STEPS`, `RUN_TIMEOUT_SECONDS` | Limits per question | 12, 220 |
| `EXTRACTION_MAX_PAGES`, `EXTRACTION_TIMEOUT_SECONDS` | Limits per attached document | 5, 120 |

On the API side: `Assistant__ServiceUrl`, `Assistant__ServiceKey`, `Assistant__TimeoutSeconds` (240). Leaving `Assistant__ServiceUrl` unset switches Ask Athera off.

## A separate OCR model (not run here)
The main model read the sample purchase orders correctly, so none is installed. If real documents prove harder, set `ATHERA_ASSISTANT_OCR_MODEL_BASE_URL` and `ATHERA_ASSISTANT_OCR_MODEL_NAME`: image pages are then sent to that endpoint with the prompt `OCR:` and its text is structured by the main model. The Owner named PaddleOCR-VL-1.6 for this. Its model card describes an OpenAI-compatible server through vLLM on a GPU (`vllm serve PaddlePaddle/PaddleOCR-VL-1.6 --trust-remote-code …`) and community MLX and GGUF builds for Apple Silicon. None of these was started or measured in this workstream; the switch itself is covered by a test with a stand-in endpoint. Note that the full PaddleOCR-VL pipeline also runs a layout model before recognition; calling the recognition model alone with `OCR:` on a whole page is the simple form and may read complex layouts less well.

## A GPU server (not run here)
Any server that exposes the OpenAI chat-completions API with tool calling works, for example vLLM started with tool calling enabled and the tool-call parser named on the model's card. Model, quantisation, hardware and hosting are the Owner's decision (OD-28) and nothing here selects them. Before a model is adopted, rerun `docs/evidence/S45/real-model/` against it and compare.

## When it does not work
| Symptom | Likely cause |
|---|---|
| No "Ask Athera" button | `Assistant__ServiceUrl` unset, or the person lacks `assistant.use` in that entity |
| "Ask Athera is not available right now" | Service or model not running, or the model took longer than the run limit |
| Service refuses to start: model host | `MODEL_BASE_URL` is not loopback, private or allow-listed |
| Every document "could not be read" | Check the service log line `assistant_intake … reason=`; it names the stage without any document content |
| Answers ignore part of a long result | Context length too small for the model server |
