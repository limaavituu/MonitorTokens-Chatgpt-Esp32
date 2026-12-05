# Ferramentas opcionais

O programa no computador e o firmware não dependem de Python. O script desta pasta serve apenas para gerar novamente as imagens de prévia em `docs`.

## Renderizar a tela

Com Python e pip instalados:

```powershell
python -m pip install -r tools/requirements.txt
python tools/render_oled_preview.py
```

O renderizador lê o bitmap incluído no firmware e a fonte `glcdfont.c` da biblioteca Adafruit GFX instalada por `Compilar-Firmware.ps1` em `.arduino/libraries`. Ele não precisa da imagem de referência original e não acessa dados da conta.

Para usar uma fonte instalada em outro local, informe o caminho:

```powershell
python tools/render_oled_preview.py --font CAMINHO_DA_BIBLIOTECA/glcdfont.c --used 94 --reset "5d 22h"
```

`--used` é o percentual consumido fictício: o script converte para saldo restante, assim como o OLED. Por padrão, 94% consumidos geram uma barra com 6% restantes. O argumento `--reset` é apenas uma legenda ilustrativa.

O resultado é uma simulação em pixels com a mesma fonte e o mesmo bitmap; o script não executa o firmware nem confirma o funcionamento no hardware. As cores reais dependem do painel. O bitmap e as prévias mantêm os avisos de elementos de terceiros em [NOTICE](../NOTICE).
