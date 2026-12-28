import pytest


# Os testes nunca chamam o Gemini de verdade, mesmo com a chave no .env
@pytest.fixture(autouse=True)
def sem_chave_do_gemini(monkeypatch):
    monkeypatch.delenv("GEMINI_API_KEY", raising=False)
