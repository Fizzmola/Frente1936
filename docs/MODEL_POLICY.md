# Política de modelos

El gestor elige antes de cada intento; nadie cambia modelos a mano. La tabla ejecutable es [models.json](models.json).

| Perfil | Claude Code | Codex |
|---|---|---|
| LIGERO | haiku, bajo | gpt-6.1-terra, bajo |
| NORMAL | sonnet, medio | gpt-6.2-sol, medio |
| COMPLEJO | sonnet, alto; sustituto opus | gpt-6.2-sol, alto |
| CRITICO | opus, alto | gpt-6.2-astra, alto; sustituto gpt-6.2-sol |

- Un modelo solo se usa si `SETUP.bat` lo ha comprobado en ese PC. Si cambian los planes o la CLI, repite `SETUP.bat`.
- El último intento correctivo sube un perfil, una sola vez.
- Sin cuota en Claude, Codex sigue en la misma rama y tarea. Se vuelve a Claude cuando pasa la hora de reinicio que comunicó su CLI.
- Un límite solo de Opus o Sonnet excluye esa familia, no todo Claude.
- Se solicita un alias; el modelo observado queda en la evidencia de cada tarea.

## Coste

Las variables con claves de API no llegan a los agentes y solo se admite una sesión de suscripción. Según Anthropic, `claude -p` con sesión del plan consume los límites de la suscripción (actualización del 7 de octubre de 2026). Los créditos adicionales de la cuenta no se pueden consultar desde aquí: deben estar desactivados.

Fuentes, consultadas el 2026-12-16:

- <https://code.claude.com/docs/en/cli-reference>, <https://code.claude.com/docs/en/headless>, <https://code.claude.com/docs/en/errors>, <https://code.claude.com/docs/en/model-config>
- <https://support.claude.com/en/articles/15036540-use-claude-agent-sdk-with-your-claude-plan>
- <https://learn.chatgpt.com/docs/developer-commands?surface=cli>, <https://learn.chatgpt.com/docs/models>

La página de modelos de Codex mostraba listas distintas según la copia. Por eso sus identificadores son candidatos hasta que los verifique `SETUP.bat`.
