# Princípios de engenharia

1. **O repositório é o sistema de registro.** Uma decisão necessária para modificar o produto deve ser encontrável aqui.
2. **Mapa antes de manual.** Pontos de entrada são curtos e levam à fonte temática correta.
3. **Invariantes no código.** Se uma regra importa repetidamente, transforme-a em teste, análise ou script com mensagem de correção.
4. **Fronteiras explícitas.** Dados externos são tipados na entrada; UI, rede, persistência e modelos têm direções de dependência claras.
5. **Feedback local rápido.** O mesmo comando deve funcionar para humanos, agentes e CI.
6. **Falhas visíveis.** Erros não são engolidos; devem permitir diagnóstico e recuperação proporcionais.
7. **Dívida pequena e rastreável.** Limitações conhecidas entram no rastreador e são pagas continuamente.
8. **Autonomia dentro dos limites.** Implementações podem variar desde que preservem comportamento, legibilidade e invariantes verificadas.
