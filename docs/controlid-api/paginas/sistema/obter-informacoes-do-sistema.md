<!-- fonte: https://www.controlid.com.br/docs/access-api-pt/sistema/obter-informacoes-do-sistema/ -->

# Obter informações do sistema

Obtém as seguintes informações e estatísticas do sistema: tempo ligado, horário do equipamento, tamanho e utilização das memórias RAM e flash, licença, informações da rede (endereço IP, máscara de rede e gateway), número de série do equipamento, versão do firmware e modo de operação standalone ou online.

### POST /system_information.fcgi NEW!

*Parâmetros*

- Esta chamada não possui parâmetros.

*Resposta*

- **uptime** *(objeto JSON)*: Indica há quanto tempo o equipamento está ligado. Contém as seguintes chaves:
  > - **days** *(int)*: Contém os dias do uptime.
  > - **hours** *(int)*: Contém as horas do uptime (valores entre 0 e 23).
  > - **minutes** *(int)*: Contém os minutos do uptime (valores entre 0 e 59).
  > - **seconds** *(int)*: Contém os segundos do uptime (valores entre 0 e 59).
- **time** *(int)*: Contém a data e hora do equipamento em [Unix Timestamp](http://pt.wikipedia.org/wiki/Era_Unix).
- **daylight_savings_time_active** *(bool)*: Indica se o horário de verão está ativo no momento.
- **memory** *(objeto JSON)*: Contém informações sobre a memória do equipamento. Contém as seguintes chaves:
  > - **disk** *(objeto JSON)*: Contém informações sobre a memória não volátil do equipamento. Contém as seguintes chaves:
  >   > - **free** *(int)*: Espaço livre da memória não volátil (em bytes).
  >   > - **total** *(int)*: Tamanho total da memória não volátil (em bytes).
  > - **ram** *(objeto JSON)*: Contém informações sobre a memória volátil do equipamento. Contém as seguintes chaves:
  >   > - **free** *(int)*: Espaço livre da memória volátil (em bytes).
  >   > - **total** *(int)*: Tamanho total da memória volátil (em bytes).
- **license** *(objeto JSON)*: Contém informações sobre a licença. Contém as seguintes chaves:
  > - **users** *(int)*: Contém o número máximo de usuários permitidos pela licença em uso.
  > - **device** *(int)*: Contém o número máximo de equipamentos controlados por este equipamento, de acordo com o limite imposto pela licença.
  > - **type** *(int)*: Contém o tipo da licença.
- **biometrics** *(objeto JSON)*: Contém informações sobre as biometrias do equipamento. Contém a seguinte chave:
  > - **max_num_records** *(int)*: Contém o número máximo de biometrias que podem ser armazenadas no aparelho.
  > - **max_possible_num_records** *(int)*: Contém o número máximo de faces que o equipamento pode suportar, considerando os upgrades de capacidade disponíveis. Disponível nas versões **[V6](../particularidade-dos-produtos/versoes-de-firmware.md)**, **[V7](../particularidade-dos-produtos/versoes-de-firmware.md)** e **[V8](../particularidade-dos-produtos/versoes-de-firmware.md)**.
- **network** *(objeto JSON)*: Contém informações sobre a rede. Contém as seguintes chaves:
  > - **mac** *(string)*: Contém o endereço físico (MAC) do equipamento.
  > - **ip** *(string)*: Contém o endereço IP do equipamento.
  > - **netmask** *(string)*: Contém a máscara de rede (netmask) do equipamento.
  > - **gateway** *(string)*: Contém o endereço do roteador (gateway) do equipamento.
  > - **web_server_port** *(int)*: Contém a porta do servidor web em uso.
  > - **ssl_enabled** *(bool)*: Indica se o SSL está ativado (HTTPS).
  > - **dhcp_enabled** *(bool)*: Indica se o DHCP está ativado.
  > - **ten_mbps** *(bool)*: Indica se a conexão está limitada a uma velocidade de 10 Mbps.
  > - **primary_dns** *(string)*: Contém o DNS primário do equipamento.
  > - **secondary_dns** *(string)*: Contém o DNS secundário do equipamento.
  > - **custom_hostname_enabled** *(bool)*: Indica se o hostname customizado está habilitado.
  > - **device_hostname** *(string)*: Contém o hostname do equipamento.
  > - **self_signed_certificate** *(bool)*: Indica se o servidor web usa certificado SSL autoassinado.
  > - **auto_dns_enabled** *(bool)*: Indica se a obtenção automática dos servidores DNS está habilitada. Disponível apenas na versão **[V6](../particularidade-dos-produtos/versoes-de-firmware.md)**.
  > - **ip_wifi**, **netmask_wifi** e **gateway_wifi** *(string)*: Endereço IP, máscara de rede e gateway da interface Wi-Fi. Enviados apenas quando o Wi-Fi está habilitado. Disponível apenas na versão **[V8](../particularidade-dos-produtos/versoes-de-firmware.md)**.
  > - **dhcp_enabled_wifi** *(bool)*: Indica se o DHCP está ativado na interface Wi-Fi. Enviado apenas quando o Wi-Fi está habilitado. Disponível apenas na versão **[V8](../particularidade-dos-produtos/versoes-de-firmware.md)**.
- **auth802_1x** *(objeto JSON)*: Contém informações sobre a autenticação 802.1X da interface cabeada. Contém as seguintes chaves:
  > - **enabled** *(bool)*: Indica se a autenticação 802.1X está habilitada.
  > - **login** *(string)*: Contém o login (identidade) usado na autenticação 802.1X.
  > - **eap_auth** *(int)*: Contém o código do método de autenticação EAP configurado.
  > - **inner_auth** *(int)*: Contém o código do método de autenticação interna (fase 2) configurado.
  > - **has_certificate** *(bool)*: Indica se há certificado de CA carregado para o 802.1X.
  > - **uses_certificate** *(bool)*: Indica se a autenticação 802.1X usa certificado.
  > - **has_tls_private_key** *(bool)*: Indica se há chave privada EAP-TLS no equipamento. Disponível nas versões **[V6](../particularidade-dos-produtos/versoes-de-firmware.md)**, **[V7](../particularidade-dos-produtos/versoes-de-firmware.md)** e **[V8](../particularidade-dos-produtos/versoes-de-firmware.md)**.
  > - **private_key** *(objeto JSON)*: Enviado apenas quando há chave privada EAP-TLS. Contém a chave **self-generated** *(bool)*, que indica se a chave foi gerada pelo próprio equipamento. Disponível nas versões **[V6](../particularidade-dos-produtos/versoes-de-firmware.md)**, **[V7](../particularidade-dos-produtos/versoes-de-firmware.md)** e **[V8](../particularidade-dos-produtos/versoes-de-firmware.md)**.
  > - **has_tls_certificate** *(bool)*: Indica se há certificado de cliente EAP-TLS no equipamento. Disponível nas versões **[V6](../particularidade-dos-produtos/versoes-de-firmware.md)**, **[V7](../particularidade-dos-produtos/versoes-de-firmware.md)** e **[V8](../particularidade-dos-produtos/versoes-de-firmware.md)**.
- **auth802_1x_wifi** *(objeto JSON)*: Mesmas chaves de **auth802_1x**, referentes à interface Wi-Fi. Enviado apenas quando o Wi-Fi está habilitado. Disponível apenas na versão **[V8](../particularidade-dos-produtos/versoes-de-firmware.md)**.
- **serial** *(string)*: Contém o número de série do equipamento.
- **version** *(string)*: Contém a versão do firmware em uso.
- **device_id** *(string)*: Contém o número de identificação do equipamento.
- **secbox_version** *(string)*: Contém a versão de firmware da secbox em uso.
- **iDCloud_code** *(string)*: Contém o código responsável pela autenticação do equipamento no [iDCloud](https://idcloud.com.br/).
- **online** *(bool)*: Indica se o equipamento está funcionando em algum [modo online](../modos-de-operacao/introducao-aos-modos-de-operacao.md).
- **online_available** *(bool)*: Indica se o equipamento pode operar em modo online. Será *false* em iDFlex e iDAccess Nano antes do upgrade Enterprise (através de [licença](../particularidade-dos-produtos/update-idflex-idaccess-nano.md)). Em todos os demais casos será *true*.
- **device_name** *(string)*: Contém o primeiro nome do equipamento.
- **device_two_names** *(string)*: Contém os dois primeiros nomes do equipamento.
- **ubi0_stats**, **ubi1_stats** e **ubi2_stats** *(int)*: Contêm o número máximo de erros registrados em cada partição UBI da memória flash (NAND). Disponível apenas em **equipamentos da linha iDAccess**.

## Código OEM

A sigla OEM vem de *Original Equipment Manufacturer*, ou fabricante do equipamento original. O código OEM é um valor string que identifica a marca OEM do equipamento, ou seja, a qual integrador ele está vinculado. Pode ser lido livremente, mas só pode ser alterado com uma chave de licença válida fornecida pela Control iD.

O recurso facilita o vínculo do equipamento a um integrador e exige parceria comercial com a Control iD. A licença é válida para um único equipamento, pois é gerada a partir do número de série dele. Para obtê-la, o parceiro deve entrar em contato com a Control iD e informar o número de série do equipamento e o código OEM desejado.

O código OEM é preservado na atualização de firmware e no reset de fábrica.

Além da API, o código pode ser configurado:

- GUI - Configurações > Configurações Gerais > Licenças > Código OEM
- Web - Configurações > Código OEM
- Linha iDAccess - menu de configurações na tela do equipamento (no iDBlock com display, no menu principal)

### GET /get_oem_code.fcgi

Retorna o código OEM atual do equipamento.

*Parâmetros*

- Esta chamada não possui parâmetros.

*Resposta*

- **oem_code** *(string)*: Valor atual do código OEM. String vazia quando o equipamento não tem código OEM.

#### Exemplo de requisição

```
$.ajax({
    url: "/get_oem_code.fcgi?session=" + session,
    type: 'GET'
});
```

#### Exemplo de resposta

```
{
    "oem_code": "CID"
}
```

### POST /set_oem_code.fcgi

Define o código OEM do equipamento. Requer uma chave de licença válida.

*Parâmetros*

- **oem_code** *(string)*: **Obrigatório.** Novo valor do código OEM.
- **license** *(string)*: **Obrigatório.** Chave de licença que autoriza a alteração, fornecida pela Control iD.

*Resposta*

- Em caso de sucesso, esta chamada não possui retorno.
- Se a licença não corresponder ao código informado, a chamada retorna o erro "Invalid license and OEM code".
- Na linha iDAccess, um código com quebra de linha é recusado com o erro "Invalid OEM code: line breaks are not allowed".

#### Exemplo de requisição

```
$.ajax({
    url: "/set_oem_code.fcgi?session=" + session,
    type: 'POST',
    contentType: 'application/json',
    data: JSON.stringify({
        oem_code: "MYOEM",
        license: "ABCDE12345"
    })
});
```

O novo código passa a valer imediatamente, sem necessidade de reiniciar o equipamento.

### Firmware aprovado pelo OEM NEW!

Permite que o integrador OEM controle a versão de firmware instalada pelo [modo de update](../sistema/reiniciar-em-modo-de-update.md). Definir a versão aprovada exige um código OEM vinculado ao equipamento e a chave de licença correspondente, fornecida pela Control iD.

Quando o equipamento tem um código OEM e uma versão aprovada definida, a atualização feita pelo modo de update instala a versão aprovada em vez da mais recente publicada. Assim, uma nova versão de firmware só chega ao equipamento depois de aprovada pelo integrador.

Também é possível aprovar uma versão anterior à atual. Esse caso é um downgrade, restrito a uma lista de versões validadas; veja [Downgrade para versões validadas](../sistema/obter-informacoes-do-sistema.md#downgrade-oem).

#### POST /set_oem_approved_fw.fcgi

Define a versão de firmware aprovada pelo OEM, ou remove a restrição.

*Parâmetros*

- **oem_code** *(string)*: **Obrigatório.** Código OEM. Deve ser o mesmo código OEM já vinculado ao equipamento.
- **license** *(string)*: **Obrigatório.** Chave de licença do código OEM para este equipamento, fornecida pela Control iD.
- **approved_fw** *(string)*: **Obrigatório.** Versão aprovada, no formato `major.minor.patch` (por exemplo, `"7.14.0"`). Deve ter a mesma versão *major* do firmware atual. Se for anterior à versão atual, deve estar na lista de [get_oem_downgrade_approved_versions](../sistema/obter-informacoes-do-sistema.md#post-get_oem_downgrade_approved_versionsfcgi) (veja [Downgrade para versões validadas](../sistema/obter-informacoes-do-sistema.md#downgrade-oem)). Uma string vazia (`""`) remove a restrição. Remover o código OEM do equipamento também remove a versão aprovada.

*Resposta*

- Em caso de sucesso, retorna um objeto JSON vazio.

Erros possíveis:

- "Cannot set an approved firmware version: invalid OEM code/license": a licença não é válida para o código OEM neste equipamento.
- "Cannot set an approved firmware version: OEM code does not match the equipment's linked OEM code": o código OEM é diferente do vinculado ao equipamento.
- "Invalid firmware version: ...": **approved_fw** não está no formato `major.minor.patch`.
- "Approved firmware version ... must have the same major version as the equipment's current firmware ...": a versão *major* é diferente da atual.
- "Approved firmware version ... is not an approved OEM downgrade target": a versão é anterior à atual e não está na lista de versões aprovadas para downgrade.

##### Exemplo de requisição

```
$.ajax({
    url: "/set_oem_approved_fw.fcgi?session=" + session,
    type: 'POST',
    contentType: 'application/json',
    data: JSON.stringify({
        oem_code: "MYOEM",
        license: "ABCDE12345",
        approved_fw: "7.14.0"
    })
});
```

##### Exemplo de resposta

```
{}
```

#### Ler a versão aprovada pela configuração

A versão aprovada também aparece no parâmetro **oem_approved_fw** do módulo **general**, lido por [get_configuration](../configuracoes/obter-configuracoes.md). Uma string vazia indica que não há restrição.

O parâmetro só pode ser alterado por [set_oem_approved_fw](../sistema/obter-informacoes-do-sistema.md#post-set_oem_approved_fwfcgi), que confere a licença a cada chamada. Não inclua **oem_approved_fw** em [set_configuration](../configuracoes/modificar-configuracoes.md): a requisição é recusada com o erro "Use the set_oem_approved_fw command to change this parameter".

##### Exemplo de requisição

```
$.ajax({
    url: "/get_configuration.fcgi?session=" + session,
    type: 'POST',
    contentType: 'application/json',
    data: JSON.stringify({
        general: ["oem_approved_fw"]
    })
});
```

##### Exemplo de resposta

```
{
    "general": {
        "oem_approved_fw": "7.14.0"
    }
}
```

#### Downgrade para versões validadas

Atenção: downgrade não recomendado

O downgrade de firmware não é recomendado. Essa opção está disponível apenas para uma lista de versões validadas pela Control iD, a fim de reduzir impactos operacionais que porventura possam ocorrer em novas versões de firmware.

Se a versão aprovada for anterior à versão atual, a atualização pelo modo de update é um downgrade, aceito apenas para as versões retornadas por [get_oem_downgrade_approved_versions](../sistema/obter-informacoes-do-sistema.md#post-get_oem_downgrade_approved_versionsfcgi). O downgrade exige restaurar as configurações de fábrica, e o modo de update pede essa confirmação antes de instalar.

Consultar a lista de versões validadas para downgrade não exige código OEM nem licença.

#### POST /get_oem_downgrade_approved_versions.fcgi

Retorna a lista de versões de firmware aceitas como destino de downgrade OEM. É uma lista, e não um piso: uma versão fora dela não é aceita, mesmo que uma versão mais antiga esteja na lista.

A lista vem do próprio firmware. Após um downgrade, continua valendo a lista gravada pela versão mais nova que já esteve instalada no equipamento.

*Parâmetros*

- Esta chamada não possui parâmetros.

*Resposta*

- **versions** *(array de strings)*: Versões aceitas como destino de downgrade, no formato `major.minor.patch`.

##### Exemplo de requisição

```
$.ajax({
    url: "/get_oem_downgrade_approved_versions.fcgi?session=" + session,
    type: 'POST',
    contentType: 'application/json'
});
```

##### Exemplo de resposta

```
{
    "versions": ["7.12.0", "7.13.2"]
}
```
