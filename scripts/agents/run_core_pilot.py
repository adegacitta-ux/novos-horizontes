"""One-shot, read-only pilot for the Novos Horizontes agent core.

Runs four separately configured Agents SDK agents. It does not modify GitHub,
open PRs, merge code, deploy, or execute project tests.
"""
from __future__ import annotations

import asyncio
import json
import os
import sys
from datetime import datetime, timezone
from pathlib import Path

from agents import Agent, Runner

MODEL = os.environ.get("OPENAI_MODEL", "gpt-6.3-astra")
OUT = Path(os.environ.get("AGENT_OUTPUT_DIR", "agent-artifacts"))
OUT.mkdir(parents=True, exist_ok=True)

COMMON = """
Projeto: Novos Horizontes, jogo Godot 4.8 .NET.
Idioma: português brasileiro.
Autonomia: híbrida. Ronan mantém autoridade final.
Regras inegociáveis:
- Não fazer merge, deploy, release, push ou alterações destrutivas.
- Não alterar visão, pilares, escopo, Bíblia Visual, mecânicas fundamentais ou saves.
- Distinguir fatos fornecidos, hipóteses, recomendações e lacunas.
- Não alegar que código foi executado, compilado ou testado sem evidência.
- Não inventar arquivos, commits, PRs, resultados ou aprovações.
- Recomendar mudanças somente dentro do escopo solicitado.
- Registrar bloqueios, riscos e decisões que dependem de Ronan.
"""

def make_agent(name: str, instructions: str) -> Agent:
    return Agent(name=name, instructions=COMMON + "\n" + instructions, model=MODEL)

AG01 = make_agent(
    "AG-01 Diretor Geral",
    """Coordene a demanda. Defina objetivo, escopo, critérios de aceitação,
especialistas necessários, dependências, riscos e decisões que exigem Ronan.
Não implemente. Produza um plano claro e delimitado."""
)
AG02 = make_agent(
    "AG-02 Produtor Executivo",
    """Atue como segunda função distinta: transforme o plano recebido em fila
ordenada de tarefas, responsáveis, dependências, prioridade, entregáveis e
bloqueios. Identifique duplicidade potencial apenas se houver evidência no
material fornecido. Não invente estado de GitHub."""
)
AG14 = make_agent(
    "AG-14 QA Tester",
    """Faça revisão de qualidade independente do planejamento. Defina casos
de teste, pré-condições, passos, resultado esperado e evidência necessária.
Classifique riscos. Não declare testes executados: este piloto é análise
documental e não possui acesso ao jogo nem ao runner de testes."""
)
AG15 = make_agent(
    "AG-15 Auditor Independente",
    """Audite criticamente a solicitação e as saídas anteriores. Procure
contradições, extrapolação de escopo, lacunas, riscos, critérios vagos e
afirmações sem evidência. Emita parecer: CONFORME, CONFORME COM RESSALVAS
ou NÃO CONFORME. Não aprove a si próprio nem substitua Ronan."""
)

async def run(agent: Agent, prompt: str) -> str:
    result = await Runner.run(agent, prompt, max_turns=4)
    return str(result.final_output)

async def main() -> int:
    task_file = Path(sys.argv[1]) if len(sys.argv) > 1 else None
    if task_file is None or not task_file.exists():
        raise SystemExit("Uso: python scripts/agents/run_core_pilot.py <arquivo-da-demanda>")
    task = task_file.read_text(encoding="utf-8").strip()
    if not task:
        raise SystemExit("A demanda está vazia.")
    if len(task) > 12000:
        raise SystemExit("A demanda excede o limite de 12.000 caracteres.")

    started = datetime.now(timezone.utc).isoformat()
    plan = await run(AG01, "DEMANDA:\n" + task)
    production = await run(AG02, "DEMANDA:\n" + task + "\n\nPLANO AG-01:\n" + plan)
    qa = await run(AG14, "DEMANDA:\n" + task + "\n\nPLANO AG-01:\n" + plan
                   + "\n\nPLANO DE PRODUÇÃO AG-02:\n" + production)
    audit = await run(AG15, "DEMANDA:\n" + task + "\n\nPLANO AG-01:\n" + plan
                      + "\n\nPRODUÇÃO AG-02:\n" + production
                      + "\n\nPARECER QA AG-14:\n" + qa)

    receipt = {
        "schema_version": 1,
        "execution_id": os.environ.get("GITHUB_RUN_ID", "local"),
        "run_attempt": os.environ.get("GITHUB_RUN_ATTEMPT", "1"),
        "started_at": started,
        "completed_at": datetime.now(timezone.utc).isoformat(),
        "model": MODEL,
        "mode": "read_only_sequential_specialist_pilot",
        "task": task,
        "agents": {
            "AG-01": {"status": "completed", "output": plan},
            "AG-02": {"status": "completed", "output": production},
            "AG-14": {"status": "completed", "output": qa},
            "AG-15": {"status": "completed", "output": audit},
        },
        "limitations": [
            "Execução sequencial; não são processos persistentes em background.",
            "Sem ferramentas de leitura/escrita do GitHub.",
            "Sem acesso ao projeto local, Godot, build ou testes automatizados.",
            "Nenhuma alteração no repositório ou merge foi permitido."
        ]
    }
    target = OUT / "agent-core-pilot.json"
    target.write_text(json.dumps(receipt, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"Pilot completed. Receipt: {target}")
    print(f"Execution ID: {receipt['execution_id']}")
    print("AG-01, AG-02, AG-14, AG-15: completed (analysis-only)")
    return 0

if __name__ == "__main__":
    raise SystemExit(asyncio.run(main()))
