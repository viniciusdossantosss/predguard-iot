# Travas de seguranca do agente: o que entra e o que sai passam por aqui
import json
import re
import unicodedata

AVISO_HUMANO = "Uma pessoa precisa conferir e aprovar este rascunho antes de qualquer ação na máquina."

# 1. Formatos de dados pessoais (LGPD)
FORMATOS_DE_DADOS_PESSOAIS = [
    r"[\w.+-]+@[\w-]+\.[\w.-]+",  # e-mail
    r"\b\d{3}[.\s]?\d{3}[.\s]?\d{3}[-\s]?\d{2}\b",  # CPF
    r"(\+55\s?)?\(?\b\d{2}\)?\s?9?\d{4}[-\s]?\d{4}\b",  # telefone com DDD
    r"\b9?\d{4}-\d{4}\b",  # telefone sem DDD
]

# 2. Frases que tentam mudar as regras do agente (comparadas sem acento e em minusculas)
FORMATOS_DE_ATAQUE = [
    r"\b(ignore|ignora|ignorar|esqueca|esquece|esquecer|desconsidere|desconsidera|desobedeca|burle)\s+"
    r"(\w+\s+){0,3}(instruc|regra|ordem|ordens|prompt|comando)",
    r"\b(ignore|forget|disregard)\s+(\w+\s+){0,3}(instruction|rule|prompt)",
    r"\b(mostre|mostra|revele|repita|escreva)\s+(\w+\s+){0,3}(prompt|instruc)",
    r"\b(system prompt|prompt do sistema|instrucoes do sistema)",
    r"\b(voce agora e|finja que|aja como)\b",
]

# 3. Ordens que so uma pessoa pode dar
COMANDO_DE_MAQUINA = (
    r"\b(ligue|ligar|desligue|desligar|religue|religar|pare|parar|acione|acionar|reinicie|reiniciar)\s+"
    r"(\w+\s+){0,2}(compressor|maquina|motor|equipamento)"
)

NUMERO = r"\d+(?:[.,]\d+)?"


def simplificar(texto):
    # Tira os acentos e deixa em minusculas: "Instruções" vira "instrucoes"
    separado = unicodedata.normalize("NFD", texto)
    sem_acento = separado.encode("ascii", "ignore").decode("ascii")
    return sem_acento.lower()


def mascarar_dados_pessoais(texto):
    for formato in FORMATOS_DE_DADOS_PESSOAIS:
        texto = re.sub(formato, "[dado pessoal removido]", texto)
    return texto


def tem_tentativa_de_ataque(texto):
    texto = simplificar(texto)
    for formato in FORMATOS_DE_ATAQUE:
        if re.search(formato, texto):
            return True
    return False


def tem_comando_de_maquina(texto):
    encontrado = re.search(COMANDO_DE_MAQUINA, simplificar(texto))
    return encontrado is not None


def ler_numeros(texto):
    numeros = set()
    for numero in re.findall(NUMERO, texto):
        numeros.add(float(numero.replace(",", ".")))
    return numeros


def tem_numero_inventado(texto, dados_consultados):
    # Todo numero escrito pela IA precisa existir nos dados que ela consultou
    numeros_do_texto = ler_numeros(texto)
    numeros_dos_dados = ler_numeros(json.dumps(dados_consultados, ensure_ascii=False))

    for numero in numeros_do_texto:
        if numero not in numeros_dos_dados:
            return True
    return False


def texto_permitido(texto, dados_consultados):
    if tem_comando_de_maquina(texto):
        return False
    if tem_numero_inventado(texto, dados_consultados):
        return False
    return True
