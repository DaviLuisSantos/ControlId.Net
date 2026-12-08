# Cobertura das APIs da Control iD

- [Linha de acesso](#endpoints-chamados-no-equipamento): iDAccess, iDFlex, iDFace, iDBox, iDUHF.
- [REP iDClass](#rep-idclass): relógios de ponto.


Levantamento atualizado em 2026-11-20 sobre as **96 páginas** (dump em [`docs/controlid-api`](controlid-api/README.md)) da [documentação oficial da linha de acesso](https://www.controlid.com.br/docs/access-api-pt/). Cada endpoint, objeto, evento e seção de configuração
documentados tem um método, modelo ou rota tipados no pacote.

| Item | Cobertura | Validação em equipamento |
| --- | --- | --- |
| Endpoints chamados no equipamento | 169 de 169, sem contar HID e OEM; 2 fora por decisão: `tests/ControlId.Net.Tests/Cobertura/nao-cobrir.txt` | parcial |
| Rotas que o equipamento chama no seu servidor (Monitor, Push, modo online) | todas, no `ControlId.Net.AspNetCore` | parcial |
| Objetos (`load/create/modify/destroy_objects`) | 37 de 37, com modelo e CRUD tipado | parcial |
| Seções de configuração | 34 seções, 245 parâmetros | parcial |
| Chaves do leitor HID e código OEM (`IAccessProvisioningClient`, ADR 0024) | 11 endpoints implementados, fora do total acima | **não validado** |
| REP iDClass (`RepClient`) | 47 comandos implementados, fora do total acima | **não validado** |

"Cobertura" quer dizer método tipado conforme a documentação, não teste em hardware. O que já foi observado num equipamento
real, operação por operação, está na [matriz de validação](matriz-validacao.md).

A lista de endpoints abaixo é a mesma do teste `DocumentationCoverageTests`, que chama cada método contra um
equipamento simulado e confere o endpoint e o método HTTP. Ao surgir um endpoint novo na documentação,
acrescente-o ao teste.


## Endpoints chamados no equipamento

### Sessão

| Endpoint | HTTP | Método |
| --- | --- | --- |
| `login.fcgi` | POST | `LoginAsync()` |
| `logout.fcgi` | POST | `LogoutAsync()` |
| `session_is_valid.fcgi` | POST | `IsSessionValidAsync()` |
| `change_login.fcgi` | POST | `ChangeLoginAsync("novo", "senha")` |

### Objetos

| Endpoint | HTTP | Método |
| --- | --- | --- |
| `load_objects.fcgi` | POST | `GetUsersAsync()` |
| `create_objects.fcgi` | POST | `CreateObjectAsync(new AccessArea { Name = "x" })` |
| `modify_objects.fcgi` | POST | `UpdateObjectAsync(new AccessArea { Id = 1, Name = "x" })` |
| `create_or_modify_objects.fcgi` | POST | `CreateOrModifyObjectsAsync("users", new[] { new AccessUser { Id = 1 } })` |
| `destroy_objects.fcgi` | POST | `DeleteObjectAsync<AccessArea>(1)` |
| `report_generate.fcgi` | POST | `GenerateReportAsync(new ReportRequest("users"))` |
| `export_afd.fcgi` | POST | `ExportAfdAsync()` |
| `export_audit_logs.fcgi` | POST | `ExportAuditLogsAsync()` |
| `template_sync_init.fcgi` | POST | `StartTemplateSyncAsync()` |
| `template_sync_end.fcgi` | POST | `EndTemplateSyncAsync()` |

### Ações

| Endpoint | HTTP | Método |
| --- | --- | --- |
| `remote_user_authorization.fcgi` | POST | `AuthorizeRemotelyAsync(OnlineAuthorization.Grant(1, "x"))` |
| `execute_actions.fcgi` | POST | `OpenDoorAsync()` |
| `doors_state.fcgi` | POST | `GetDoorStatesAsync()` |
| `remote_enroll.fcgi` | POST | `StartRemoteEnrollAsync(new RemoteEnrollRequest(RemoteEnrollType.Card))` |
| `cancel_remote_enroll.fcgi` | POST | `CancelRemoteEnrollAsync()` |
| `enroller_state.fcgi` (só no Postman) | POST | `GetEnrollerStateAsync()` |
| `message_to_screen.fcgi` | POST | `ShowMessageAsync("x")` |
| `buzzer_buzz.fcgi` | POST | `BuzzAsync(TimeSpan.FromSeconds(1))` |

### Reconhecimento facial e fotos

| Endpoint | HTTP | Método |
| --- | --- | --- |
| `user_set_image.fcgi` | POST | `SetUserImageAsync(1, Bytes)` |
| `user_set_image_list.fcgi` | POST | `SetUserImagesAsync(new[] { new UserImage(1, Bytes) })` |
| `user_test_image.fcgi` | POST | `TestUserImageAsync(Bytes)` |
| `user_get_image.fcgi` | GET | `GetUserImageAsync(1)` |
| `user_get_image_list.fcgi` | POST | `GetUserImagesAsync(new long[] { 1 })` |
| `user_list_images.fcgi` | POST | `GetUserIdsWithImageAsync()` |
| `user_destroy_image.fcgi` | POST | `DeleteUserImageAsync(1)` |
| `face_template_extract.fcgi` | POST | `ExtractFaceTemplateAsync(Bytes)` |
| `face_template_extract_list.fcgi` | POST | `ExtractFaceTemplatesAsync(new[] { new FaceTemplateImage(1, Bytes) })` |
| `face_template_enroll.fcgi` | POST | `EnrollFaceTemplatesAsync(new[] { new FaceTemplateEnrollment(1, "t") })` |
| `face_template_destroy.fcgi` | POST | `DeleteAllFaceTemplatesAsync()` |
| `save_screenshot.fcgi` | POST | `CaptureCameraAsync()` |

### Logotipo e modo propaganda

| Endpoint | HTTP | Método |
| --- | --- | --- |
| `logo.fcgi` | POST | `GetLogoAsync()` |
| `logo_change.fcgi` | POST | `SetLogoAsync(Bytes)` |
| `logo_destroy.fcgi` | POST | `DeleteLogoAsync()` |
| `send_video.fcgi` | POST | `UploadAdvertisingVideoAsync(Bytes)` |
| `set_custom_video.fcgi` | POST | `SetAdvertisingModeAsync(true)` |
| `remove_custom_video.fcgi` | POST | `RemoveAdvertisingVideoAsync()` |

### Hardware

| Endpoint | HTTP | Método |
| --- | --- | --- |
| `gpio_state.fcgi` | POST | `GetGpioStateAsync(0)` |
| `led_rgb_refresh.fcgi` | POST | `RefreshLedAsync()` |
| `remote_led_control.fcgi` | POST | `SetTurnstileLedAsync(TurnstileLedEvent.Idle)` |
| `alarm_status.fcgi` | POST | `GetAlarmStatusAsync()` |

### Configurações

| Endpoint | HTTP | Método |
| --- | --- | --- |
| `get_configuration.fcgi` | POST | `GetConfigurationSectionAsync<GeneralSettings>()` |
| `set_configuration.fcgi` | POST | `SetConfigurationSectionAsync(new GeneralSettings { BeepEnabled = true })` |
| `set_network_interlock.fcgi` | POST | `SetNetworkInterlockAsync(new NetworkInterlockSettings { Enabled = true })` |
| `connection_test.fcgi` | GET | `TestInternetConnectionAsync()` |
| `ping_test.fcgi` | POST | `PingAsync("x")` |
| `nslookup_test.fcgi` | POST | `NsLookupAsync("x", "8.8.8.8")` |

### Sistema

| Endpoint | HTTP | Método |
| --- | --- | --- |
| `user_hash_password.fcgi` | POST | `HashPasswordAsync("x")` |
| `system_information.fcgi` | POST | `GetSystemInformationAsync()` |
| `set_system_network.fcgi` | POST | `SetNetworkAsync(new NetworkSettings("10.0.0.2", "255.0.0.0", "10.0.0.1"))` |
| `ssl_certificate_change.fcgi` | POST | `UploadSslCertificateAsync(Bytes)` |
| `set_vpn_information.fcgi` | POST | `SetVpnAsync(new VpnSettings())` |
| `set_vpn_file.fcgi` | POST | `UploadVpnFileAsync(Bytes, VpnFileType.Config)` |
| `get_vpn_file.fcgi` | GET | `GetVpnExampleFilesAsync()` |
| `get_vpn_information.fcgi` | GET | `GetVpnInformationAsync()` |
| `get_vpn_status.fcgi` | GET | `GetVpnStatusAsync()` |
| `has_vpn_file.fcgi` | GET | `HasVpnFileAsync()` |
| `configure_802_1X.fcgi` | POST | `Configure8021XAsync(true)` |
| `set_osdp_installation_mode.fcgi` | POST | `SetOsdpInstallationModeAsync(true)` |
| `set_system_time.fcgi` | POST | `SetSystemTimeAsync(new DateTime(2026, 1, 1))` |
| `reset_to_factory_default.fcgi` | POST | `ResetToFactoryDefaultAsync(true)` |
| `delete_admins.fcgi` | POST | `DeleteAllAdministratorsAsync()` |
| `reboot_recovery.fcgi` | POST | `RebootToUpdateModeAsync()` |
| `reboot.fcgi` | POST | `RebootAsync()` |
| `reboot` | GET | `RebootWithoutSessionAsync()` |
| `export_objects.fcgi` | POST | `ExportObjectsAsync(new[] { new ExportObjectRequest("users") })` |
| `is_valid_biometry.fcgi` | POST | `IsValidBiometryAsync("x")` |

### Particularidades de produto

| Endpoint | HTTP | Método |
| --- | --- | --- |
| `upgrade_ten_thousand_face_templates.fcgi` | POST | `ApplyFaceLicenseAsync(FaceLicense.Pro10k, "x")` |
| `upgrade_fifteen_thousand_face_templates.fcgi` | POST | `ApplyFaceLicenseAsync(FaceLicense.Pro15k, "x")` |
| `upgrade_thirty_thousand_face_templates.fcgi` | POST | `ApplyFaceLicenseAsync(FaceLicense.Pro30k, "x")` |
| `upgrade_fifty_thousand_face_templates.fcgi` | POST | `ApplyFaceLicenseAsync(FaceLicense.Pro50k, "x")` |
| `upgrade_hundred_thousand_face_templates.fcgi` | POST | `ApplyFaceLicenseAsync(FaceLicense.Pro100k, "x")` |
| `idflex_upgrade_enterprise.fcgi` | POST | `UpgradeToEnterpriseAsync("x")` |
| `make_sip_call.fcgi` | POST | `MakeSipCallAsync("100")` |
| `finalize_sip_call.fcgi` | POST | `FinalizeSipCallAsync()` |
| `get_sip_status.fcgi` | POST | `GetSipStatusAsync()` |
| `set_pjsip_audio_message.fcgi` | POST | `UploadSipCallAudioAsync(Bytes)` |
| `get_pjsip_audio_message.fcgi` | POST | `GetSipCallAudioAsync()` |
| `has_pjsip_audio_message.fcgi` | POST | `HasSipCallAudioAsync()` |
| `set_audio_access_message.fcgi` | POST | `UploadAccessAudioAsync(AccessAudioEvent.Authorized, Bytes)` |
| `get_audio_access_message.fcgi` | POST | `GetAccessAudioAsync(AccessAudioEvent.Authorized)` |
| `has_audio_access_messages.fcgi` | POST | `GetAccessAudioStatusAsync()` |
| `change_idcloud_code.fcgi` | GET | `ChangeIdCloudCodeAsync()` |

### Biometria, schema customizado, rede e leitura de hardware

| Endpoint | HTTP | Método |
| --- | --- | --- |
| `face_template_match.fcgi` | POST | `MatchFaceTemplateAsync(faceTemplate, userId)` |
| `face_template_count_distinct.fcgi` | GET | `CountFaceTemplatesAsync()` |
| `template_match.fcgi` | POST | `MatchFingerprintTemplatesAsync(templates)` |
| `object_metadata.fcgi` | POST | `GetObjectMetadataAsync()` |
| `object_add.fcgi` | POST | `CreateCustomTableAsync(table, label, fields)` |
| `object_remove.fcgi` | POST | `DeleteCustomTablesAsync(confirmation, tableIds)` |
| `object_add_field.fcgi` | POST | `AddCustomFieldAsync(table, field)` |
| `object_update_field.fcgi` | POST | `UpdateCustomFieldAsync(fieldId, field)` |
| `object_remove_fields.fcgi` | POST | `RemoveCustomFieldsAsync(confirmation, fieldIds)` |
| `export_object.fcgi` | POST | `ExportObjectCsvAsync(object, columns)` |
| `export_custom_tables_metadata.fcgi` | GET | `ExportCustomTablesMetadataCsvAsync()` |
| `get_ntp_server.fcgi` | GET | `GetNtpServerAsync()` |
| `set_ntp_server.fcgi` | POST | `SetNtpServerAsync(server1, server2)` |
| `get_ntp_server_status.fcgi` | GET | `GetNtpServerStatusAsync()` |
| `check_port_availability.fcgi` | POST | `CheckPortAvailabilityAsync(initialPort, finalPort)` |
| `get_vpn_ip.fcgi` | GET | `GetVpnIpAsync()` |
| `get_ssl_certificate.fcgi` | GET | `GetSslCertificateAsync()` |
| `get_802_1X_status.fcgi` | GET | `Get8021XStatusAsync(networkInterface)` |
| `get_ac_log.fcgi`, `get_openvpn_log.fcgi`, `get_wpa_log.fcgi`, `get_wpasupplicant_log.fcgi` | GET | `GetDeviceLogAsync(DeviceLog)` |
| `io_state.fcgi` | POST | `GetIoStateAsync()` |
| `is_identifying.fcgi` | GET | `IsIdentifyingAsync()` |
| `get_catra_info.fcgi` | GET | `GetTurnstileCountersAsync()` |
| `get_last_snapshot.fcgi` | GET | `GetLastSnapshotAsync()` |
| `device_rfid_module.fcgi` | GET | `GetRfidModuleAsync()` |
| `get_hid_last_card.fcgi` | GET | `GetHidLastCardAsync()` |
| `get_wiegand_card_read.fcgi` | GET | `GetLastWiegandReadAsync()` |
| `master_password.fcgi` | POST | `SetMasterPasswordAsync(password)`, `GetMasterPasswordInfoAsync()` |
| `recovery_password.fcgi` | POST | `SetUpdateModePasswordAsync(password)`, `RemoveUpdateModePasswordAsync()`, `GetUpdateModePasswordStatusAsync()` |

Remover tabela ou campo customizado apaga dados e exige `DataLossConfirmation`. As senhas nunca entram em mensagem de exceção nem em log.

### Específicos de produto: Wi-Fi, EAP, mídia de tela, SecBox, OSDP, licenças e redirecionamento

| Endpoint | HTTP | Método |
| --- | --- | --- |
| `set_wifi_source.fcgi` | POST | `SetWifiSourceAsync(source)` |
| `wifi_scan.fcgi` | POST | `ScanWifiAsync()` |
| `set_wifi_settings.fcgi` | POST | `SetWifiSettingsAsync(ssid, psk, bssid)` |
| `get_wifi_data.fcgi` | POST | `GetWifiDataAsync()` |
| `forget_wifi_connected_network.fcgi` | POST | `ForgetWifiConnectedNetworkAsync(confirmation)` |
| `check_ip_conflict.fcgi` | POST | `CheckIpConflictAsync(networkInterface, ip)` |
| `eap_802_1X_certificate_change.fcgi` | POST | `UploadEapCaCertificateAsync(certificate)` |
| `eap_802_1X_certificate_change_wifi.fcgi` | POST | `UploadEapCaCertificateWifiAsync(certificate)` |
| `eap_tls_802_1X_certificate_change.fcgi` | POST | `UploadEapTlsClientCertificateAsync(certificate)` |
| `eap_tls_802_1X_private_key_change.fcgi` | POST | `UploadEapTlsPrivateKeyAsync(privateKey)` |
| `eap_tls_802_1X_private_key_persist.fcgi` | POST | `PersistEapTlsPrivateKeyAsync()` |
| `get_eap_tls_csr_file.fcgi` | POST | `GetEapTlsCsrAsync(password)` |
| `send_slideshow_images.fcgi` | POST | `SendSlideshowImageAsync(filename, jpeg)` |
| `get_slideshow_images_list.fcgi` | GET | `GetSlideshowImagesAsync()` |
| `get_slideshow_image.fcgi` | GET | `GetSlideshowImageAsync(filename)` |
| `delete_slideshow_image.fcgi` | POST | `DeleteSlideshowImageAsync(filename)` |
| `remove_slideshow_images.fcgi` | POST | `RemoveAllSlideshowImagesAsync(confirmation)` |
| `set_kiosk_icon.fcgi` | POST | `SetKioskIconAsync(filename, image)` |
| `get_kiosk_icon.fcgi` | GET | `GetKioskIconAsync(filename)` |
| `delete_kiosk_icon.fcgi` | POST | `DeleteKioskIconAsync(filename)` |
| `get_kiosk_icons_list.fcgi` | GET | `GetKioskIconsAsync()` |
| `set_phone_icon.fcgi` | POST | `SetPhoneIconAsync(png)` |
| `get_phone_icon.fcgi` | GET | `GetPhoneIconAsync()` |
| `remove_phone_icon.fcgi` | POST | `RemovePhoneIconAsync()` |
| `make_sip_conference.fcgi` | POST | `MakeSipConferenceAsync(target)` |
| `set_streaming_logo.fcgi` | POST | `SetStreamingLogoAsync(png)` |
| `get_streaming_logo.fcgi` | GET | `GetStreamingLogoAsync()` |
| `remove_streaming_logo.fcgi` | POST | `RemoveStreamingLogoAsync()` |
| `device_has_secbox.fcgi` | GET | `DeviceHasSecBoxAsync()` |
| `secbox_is_active.fcgi` | GET | `IsSecBoxActiveAsync()` |
| `secbox_serial_number.fcgi` | GET | `GetSecBoxSerialNumberAsync()` |
| `update_secbox_firmware.fcgi` | POST | `UpdateSecBoxFirmwareAsync()`, `WaitSecBoxFirmwareUpdateAsync()` |
| `update_secbox_firmware_status.fcgi` | GET | `GetSecBoxFirmwareUpdateStatusAsync()` |
| `update_secbox_firmware_version.fcgi` | GET | `GetSecBoxFirmwareVersionAsync()` |
| `change_crypto_key_default.fcgi` | POST | `ChangeSecBoxCryptoKeyToDefaultAsync(confirmation)` |
| `change_crypto_key_random.fcgi` | POST | `ChangeSecBoxCryptoKeyToRandomAsync(confirmation)` |
| `reset_crypto_key.fcgi` | POST | `ResetSecBoxCryptoKeyAsync(confirmation)` |
| `set_dual_sided_secret.fcgi` | POST | `SetDualSidedSecretAsync(secret)` |
| `get_dual_sided_status.fcgi` | POST | `GetDualSidedStatusAsync()` |
| `get_osdp_installation_mode.fcgi` | GET | `GetOsdpInstallationModeAsync()` |
| `osdp_get_connection_status.fcgi` | POST | `GetOsdpConnectionStatusAsync(panelId)` |
| `osdp_get_output_capabilities.fcgi` | POST | `GetOsdpOutputCapabilitiesAsync(address)` |
| `osdp_refresh.fcgi` | POST | `RefreshOsdpAsync()` |
| `osdp_scbk.fcgi` | POST | `GetOsdpScbkAsync()`, `SetOsdpScbkAsync(scbk)` |
| `osdp_set_secure_key.fcgi` | POST | `SetOsdpSecureKeyAsync(panelId, address, scbkHex)` |
| `osdp_set_secure_type.fcgi` | POST | `SetOsdpSecureTypeAsync(panelId, address, secureType)` |
| `remote_camera_calibration.fcgi` | POST | `StartCameraCalibrationAsync(timeoutSeconds)` |
| `cancel_remote_camera_calibration.fcgi` | POST | `CancelCameraCalibrationAsync()` |
| `camera_calibration_status.fcgi` | POST | `GetCameraCalibrationStatusAsync()`, `WaitCameraCalibrationAsync()` |
| `upgrade_twenty_thousand_face_templates.fcgi` | POST | `ApplyFaceLicenseAsync(FaceLicense.Pro20k, password)` |
| `upgrade_ten_thousand_templates.fcgi` | POST | `UpgradeFingerprintCapacityAsync(password)` |
| `set_pro_operation_mode_and_reboot.fcgi` | POST | `SetProOperationModeAndRebootAsync(mode)` (reinicia o equipamento) |
| `request_redirect.fcgi` | POST | `RedirectRequestAsync(target, command, body, query)` |

Operações destrutivas (esquecer a rede Wi-Fi, apagar todos os slides, trocar ou zerar a chave do SecBox) exigem `DataLossConfirmation`. Segredos (`psk`, `scbk`, chave privada EAP, segredo do dual sided, senha do redirecionamento) nunca entram em exceção nem em log e saem mascarados no `ToString` dos modelos. A doc do OSDP escreve `nun_outputs` (sic); o modelo usa o nome literal. 

### Chaves do leitor HID e código OEM (`IAccessProvisioningClient`)

Fora do `IAccessClient`, num cliente criado só a pedido: `client.CreateProvisioningClient()` (ADR 0024). Implementado conforme a documentação, sem teste em leitor HID real.

| Endpoint | HTTP | Método |
| --- | --- | --- |
| `hid_inject_default_kek.fcgi` | POST | `InjectHidDefaultKekAsync(key, currentKek, keyId)` |
| `hid_inject_custom_kek.fcgi` | POST | `InjectHidCustomKekAsync(targetRef, kekRef, key, kek)` |
| `hid_inject_media_key.fcgi` | POST | `InjectHidMediaKeyAsync(targetRef, kekRef, key, kek)` |
| `hid_get_key_info.fcgi` | POST | `GetHidKeyInfoAsync(targetRef)` |
| `hid_set_oid.fcgi` | POST | `SetHidOidAsync(oid, bool/int/byte[])` |
| `hid_get_oid.fcgi` | POST | `GetHidOidAsync(oid)` |
| `hid_reset_config.fcgi` | POST | `ResetHidConfigAsync(confirmation)`, `RestoreHidConfigAsync(confirmation, orcoFile)`, `GetHidConfigResetStatusAsync()`, `WaitHidConfigResetAsync()` |
| `get_oem_code.fcgi` | GET | `GetOemCodeAsync()` |
| `set_oem_code.fcgi` | POST | `SetOemCodeAsync(oemCode, license)` |
| `get_oem_downgrade_approved_versions.fcgi` | POST | `GetOemDowngradeApprovedVersionsAsync()` |
| `set_oem_approved_fw.fcgi` | POST | `SetOemApprovedFirmwareAsync(oemCode, license, version)`, `ClearOemApprovedFirmwareAsync(oemCode, license)` |

Chaves, KEKs e licenças nunca entram em exceção nem em log. O reset e a restauração da configuração do leitor exigem `DataLossConfirmation`.

## Rotas que o equipamento chama no seu servidor

| Funcionalidade | Rotas | No pacote |
| --- | --- | --- |
| Monitor | `api/notifications/{dao, door, secbox, catra_event, operation_mode, device_is_alive, access_photo, usb_drive, template, user_image, face_template, card, pin, password}` | `MonitorNotifications.Parse`, `MapControlIdMonitor` |
| Push | `GET /push`, `POST /result` (comando avulso ou `transactions`) | `PushServer`, `MapControlIdPush` |
| Modo online: identificação | `new_user_identified`, `new_card`, `new_qrcode`, `new_uhf_tag`, `new_user_id_and_password`, `new_biometric_image`, `new_biometric_template`, `new_pin`, `new_face_template` | `OnlineEvents.Parse`, `MapControlIdOnline` |
| Modo online: cadastro remoto | `card_create`, `fingerprint_create`, `template_create`, `face_create`, `pin_create`, `password_create`, `face_template_create`, `tag_create` | `OnlineEvents.ParseEnroll`, `IOnlineAccessHandler.OnRemoteEnrollAsync` |
| Modo online: outros | `new_rex_log`, `new_user_enrolled` (autocadastro no quiosque, `OnlineEvents.ParseKioskEnrollment` e `IOnlineAccessHandler.OnKioskEnrollmentAsync`), `GET user_get_image`, `device_is_alive`, `session_is_valid` | `MapControlIdOnline` |
| Streaming | `rtsp://…/main_stream` (não é HTTP) | `GetRtspStreamUri` |

## Objetos

Todos os modelos têm `[ControlIdObject]` e funcionam com `GetObjectsAsync<T>`, `CreateObjectAsync<T>`,
`UpdateObjectAsync<T>` e `DeleteObjectAsync<T>`. As tabelas de associação usam `LinkAsync`/`UnlinkAsync` com `AccessLink`.

| Objeto | Modelo |
| --- | --- |
| `users`, `change_logs` | `AccessUser`, `ChangeLog` |
| `templates`, `cards`, `qrcodes`, `uhf_tags`, `pins` | `AccessTemplate`, `AccessCard`, `AccessQrCode`, `AccessUhfTag`, `AccessPin` |
| `alarm_zones`, `alarm_zone_time_zones`, `timed_alarms`, `alarm_logs` | `AlarmZone`, `AccessLink.AlarmZoneTimeZone`, `TimedAlarm`, `AlarmLog` |
| `user_roles` | `UserRole`, `SetAdministratorAsync` |
| `groups`, `user_groups` | `AccessGroup`, `AccessLink.UserGroup` |
| `scheduled_unlocks`, `scheduled_unlock_access_rules` | `ScheduledUnlock`, `AccessLink.ScheduledUnlockAccessRule` |
| `actions`, `portal_actions` | `ActionScript`, `AccessLink.PortalAction` |
| `areas`, `portals`, `area_access_rules`, `portal_access_rules` | `AccessArea`, `AccessPortal`, `AccessLink.AreaAccessRule`, `AccessLink.PortalAccessRule` |
| `access_rules`, `group_access_rules`, `user_access_rules`, `access_rule_time_zones` | `AccessRule`, `AccessLink.*` |
| `time_zones`, `time_spans`, `holidays` | `AccessTimeZone`, `AccessTimeSpan`, `AccessHoliday` |
| `contingency_cards`, `contingency_card_access_rules` | `ContingencyCard`, `AccessLink.ContingencyCardAccessRule` |
| `access_logs`, `access_log_access_rules`, `access_events` | `AccessLog`, `AccessLogAccessRule` / `GetAccessLogRuleIdsAsync`, `AccessDeviceEvent` |
| `devices`, `catra_infos`, `log_types`, `sec_boxs` | `AccessDevice`, `TurnstileInfo`, `LogType`, `SecBox` |
| `contacts`, `custom_thresholds`, `network_interlocking_rules` | `SipContact`, `CustomThreshold`, `NetworkInterlockingRule` |

## Seções de configuração

Classes em `ControlId.Access.Configuration`, usadas com `GetConfigurationSectionAsync<T>()` e
`SetConfigurationSection(s)Async`. Tipos conforme a documentação; flags 0/1 viram `bool`; parâmetros que só aparecem
em exemplos, sem descrição, ficam como `string`.

| Seção | Classe | Parâmetros |
| --- | --- | --- |
| `alarm` | `AlarmSettings` | 14 |
| `barras` | `BarrasSettings` | 9 |
| `bio_id` | `BioIdSettings` | 1 |
| `buzzer` | `BuzzerSettings` | 5 |
| `camera_overlay` | `CameraOverlaySettings` | 2 |
| `card_readerN` | `CardReaderSettings` | 2 |
| `catra` | `CatraSettings` | 4 |
| `energy` (nome inferido) | `EnergySettings` | 5 |
| `enroller` | `EnrollerSettings` | 1 |
| `face_id` | `FaceIdSettings` | 7 |
| `face_module` | `FaceModuleSettings` | 2 |
| `general` | `GeneralSettings` | 39 |
| `gpio` | `GpioSettings` | 4 |
| `hid_reader` | `HidSettings` | 7 |
| `identifier` | `IdentifierSettings` | 18 |
| `led_white` | `LedWhiteSettings` | 1 |
| `mifare` | `MifareSettings` | 5 |
| `monitor` | `MonitorSettings` | 6 |
| `ntp` | `NtpSettings` | 2 |
| `online_client` | `OnlineClientSettings` | 7 |
| `onvif` | `OnvifSettings` | 14 |
| `opening_times` | `OpeningTimesSettings` | 4 |
| `osdp` (nome inferido) | `OsdpSettings` | 7 |
| `pjsip` | `PjsipSettings` | 32 |
| `push_server` | `PushServerSettings` | 3 |
| `rfid` (nome inferido) | `RfidSettings` | 2 |
| `rs485` (nome inferido) | `Rs485Settings` | 3 |
| `sec_box` | `SecBoxSettings` | 17 |
| `sec_box` (parâmetros da SecBox) | `SecBoxSettings.OutMode`, `SecBoxSettings.WiegandFormatSize` (a antiga `SecBoxsSettings` saiu na 0.12) | 2 |
| `snmp_agent` | `SnmpAgentSettings` | 1 |
| `uhf` | `UhfSettings` | 10 |
| `video_player` | `VideoPlayerSettings` | 6 |
| `video_stream` | `VideoStreamSettings` | 1 |
| `w_out0` | `WOut0Settings` | 2 |

## Divergências da documentação e como foram tratadas

| Onde | Divergência | Decisão |
| --- | --- | --- |
| `remote_enroll` | Tabela diz `msg`; descrição e exemplo dizem `message` | `message` |
| `doors_state` | Título diz `door_state`; o exemplo, a versão em inglês e a coleção oficial do Postman usam `doors_state` | `doors_state` (até a 0.4.2 a biblioteca usava `door_state`, que dava "Invalid command") |
| `alarm_status` | `stop` tem padrão `true`, e a consulta "não tem parâmetros" | A consulta envia `stop: false` |
| `set_custom_video` | Tabela diz `custom_video_enable` (bool); exemplo usa `custom_video_enabled: "1"` | Exemplo |
| `face_template_enroll` | Tabela diz `face_tempaltes`; exemplo usa `face_templates` | `face_templates` |
| `face_template_destroy` | Título sem `.fcgi`; exemplo com `.fcgi` | Com `.fcgi` |
| `user_list_images` | GET numa página, POST na outra | Sem timestamp: POST; com `get_timestamp`: GET, como nos exemplos |
| `transactions` (Push em lote) | `transactionid` string no envio, número no resultado; `transaction_results` vs. `transactions_results` | Envia string; aceita os dois nomes e tipos |
| `logo` | Slots "de 1 a 8", mas `id=5` é "a 6ª posição" | Repassa o número recebido |
| `user_set_image_list` | Limite de 1 MB numa página e 2 MB na outra | Documentado nos dois valores |
| Eventos de acesso | Lista dos 15 tipos sem números | Numerados de 1 a 15 pela ordem (3, 7 e 11 confirmados no texto) |
| `alarm_logs.event` | Lista sem números | Mantido como `int` |
| Configuração | Módulos de Energia, RS485, RFID, HID e OSDP sem nome | Nome inferido do título e marcado nas classes; o HID foi corrigido para `hid_reader` pela coleção do Postman |
| `sec_boxs` (configuração) | O site põe `out_mode` e `wiegand_format_size` em `sec_boxs`; o Postman e a descrição de `denied_transaction_code` usam `sec_box` | `sec_box` |
| `session_is_valid` (servidor) | Resposta não documentada | `{"session_is_valid": true}` |

## Alive, limites de foto e degradações automáticas

Tudo aqui é comportamento do pacote; o que foi observado em equipamento fica nas seções "Observado num iDFace real".

- **`device_is_alive.fcgi` e `session_is_valid.fcgi` no modo online:** o equipamento chama os dois em **POST** (firmware observado) e a documentação mostra **GET**. As rotas aceitam os dois métodos e aplicam a mesma regra de token (#51).
- **Limites de foto:** não há tabela por modelo; os valores são opções de `ControlIdDeviceOptions` e valem para qualquer modelo: lado maior 1920 px (`MaxImageLongSide`), lado menor 1080 px (`MaxImageShortSide`), 2 MiB por foto (`MaxImageBytes`), 1 MiB de base64 e 100 fotos por lote de `user_set_image_list` (`MaxImageBatchBytes`, `MaxImagesPerBatch`). A foto fora do limite falha com `ControlIdImageRejectedException` antes da requisição; `ValidateImages = false` desliga a checagem para quem sabe que o modelo aceita mais (#56, #35).
- **Fallback do upsert:** `CreateOrModifyObjectsAsync` usa `create_or_modify_objects`; quando o equipamento responde "Invalid command" ou 404, o comando fica marcado como não suportado e o pacote separa quem já existe com um `load_objects` (filtro `IN` por `id`, confirmado no 6.9.12), faz `modify_objects` por `id` só desses e `create_objects` em lote para os novos. Se o equipamento recusar o filtro, volta ao `modify_objects` de cada item. O fallback não é atômico (veja o XML doc). Lotes de até `MaxObjectsPerRequest` (200) objetos (#33, #35).
- **Fallback do Push:** quando o equipamento recusa o lote em `transactions` (o 6.9.12 responde "Invalid member 'endpoint'"), o `PushServer` lembra isso por equipamento e reenfileira os comandos como envios individuais; `PushServerOptions.UseTransactions` força o modo (`null` = automático) (#35).
- **Matriz em código:** a matriz de comandos não suportados por firmware (`GetCapabilitiesAsync`, `DeviceCapabilities`) espelha as listas das seções "Observado num iDFace real"; o teste `CapabilityMatrixDocsTests` falha se o código e este documento divergirem. Ao observar um comando novo, atualize as duas pontas (#34).
- **Hora dos eventos:** `time` dos logs e eventos é a hora local do relógio do equipamento, não UTC; use as propriedades `Local*` (#50).

## Observado num iDFace real (firmware 6.9.12)

Testado em 2026-10-13 com o pacote chamando o equipamento e com o `ControlId.Net.AspNetCore` recebendo Monitor, Push e
modo online, e de novo em dezembro de 2026 (leituras e escritas reversíveis; o que ficou de fora está listado abaixo e
continua sem validação). Em 2026-12-07 foram gravados os cassetes `idface-6912-*` de `tests/ControlId.Net.Tests/Cassettes/`.
As correções que isso gerou estão no CHANGELOG.

| Assunto | Comportamento |
| --- | --- |
| `get_configuration` | Um parâmetro inexistente no modelo faz a leitura inteira falhar; o cliente o retira e repete |
| `set_configuration` | Não é atômico: aplica os parâmetros anteriores ao inexistente e depois recusa |
| `remote_user_authorization` | Exige `user_id`, `portal_id`, `user_name`, `user_image` e `actions` |
| `face_template_extract` | A resposta não traz `success` |
| `sec_boxs` | `enabled` e `door_sensor_*` só aceitam 0/1 |
| `users.user_type_id` | Vem 0 quando nulo, mas gravar 0 viola a chave estrangeira |
| `holidays` | `start`/`end` em 32 bits: datas até 19/01/2038 |
| `set_audio_access_message` | Só WAV |
| Push em lote (`transactions`) | Não aceito: "Invalid member 'endpoint'" |
| `export_audit_logs` | Exportações seguidas (~4,6 MB) precederam reinícios do equipamento com pouca memória livre |
| Logotipo | Os slots de 1 a 8 são independentes |
| Monitor (`dao`) | Números vêm como texto, e vazios como `""` (`user_id` de rosto não identificado, `confidence` de cartão) |
| `remote_enroll` | Face e cartão síncronos funcionam, e o próprio equipamento desiste em ~60 s (`TIMEOUT`); PIN responde `UNKNOWN` em segundos |
| `remote_enroll` assíncrono | Com `save: false` a tela de cadastro não abre; com `save: true` a face é gravada, mas nenhuma notificação chega pelo Monitor |
| Modo online | `new_user_identified` e `device_is_alive` chegam ao servidor e a resposta libera o acesso |
| `users.registration` | `create_objects` recusa usuário sem o campo (`NOT NULL constraint failed: users.registration`); `""` serve. `users.name` também é obrigatório. A biblioteca completa a matrícula só na criação |
| `execute_actions` | A ação `door` é aceita e **não abre nada** (iDFace tem SecBox; `doors_state` devolve `sec_boxes`); a ação `sec_box` (id 65793) abre. A resposta vem vazia, sem `actions[].status`. `OpenDoorAsync` escolhe a ação pelo `doors_state` |
| Requisições simultâneas | Atendidas uma por vez (~100 ms cada): o tempo de 32 chamadas é o mesmo com 1, 4 ou 8 simultâneas. `MaxConcurrentRequests` é respeitado, chamadas simultâneas num cliente novo fazem um único login, e a sessão expirada é refeita uma vez só |
| Usuários e objetos | Criar, ler, alterar e apagar usuário, cartão, QR Code, PIN, grupo, horário, faixa, regra, área e feriado (apagar conferido só em objetos de teste). `LinkAsync`/`UnlinkAsync` em `user_groups`, `user_access_rules`, `group_access_rules`, `area_access_rules`, `access_rule_time_zones` e `contingency_card_access_rules`. Vínculos com portal, zona de alarme e liberação programada não foram testados |
| Upsert (fallback) | `load_objects`, `modify_objects` dos existentes e `create_objects` dos novos; `SyncUserAsync` e `SyncUsersAsync` (sem `RemoveMissing`) também funcionaram |
| Carga | 10 mil usuários com cartão criados em 24 s |
| Faces | Num cadastro de 3.000 faces, 13 foram recusadas com "Too many face templates" |
| Fotos | `user_set_image`, `user_set_image_list` e `user_destroy_image` em usuários de teste. Apagar fotos em massa foi seguido de reinício do equipamento |
| Rajadas com prazo curto | Com prazo de 0,45 s: 0, 12 e 86 falhas com 1, 4 e 8 requisições simultâneas |
| Configuração (mesmo valor) | Regravar o valor lido funcionou nas seções que o aparelho devolve, menos `pjsip` ("Intercom is only available with Pro license"); `hid_reader` não foi gravada. `general` e `mifare` têm parâmetros que não voltam na leitura e ficaram de fora |
| Cadastro facial | Durante o cadastro, `enroller_state` fica em `ENROLL_FACE_STATE` com `biometry_sate` = `NOT_ENROLLING`; `EnrollAndWaitAsync` espera o `NORMAL_STATE`, lança `ControlIdTimeoutException` no prazo e cancela o cadastro (testado sem ninguém diante do aparelho) |
| `remote_user_authorization` | Negar e conceder sem ações foram aceitos, sem mudança nas portas; a tela não foi conferida |
| Tela e buzzer | `message_to_screen` e `buzzer_buzz` aceitos (tela e som não conferidos); `led_rgb_refresh` responde "Could not refresh led_rgb" |
| Digital | Criar `templates` com dado fictício falha (falta o módulo `bio_id` na configuração); não validado |
| SIP e áudio | `get_sip_status` responde "Unable to obtain SIP status"; `get_audio_access_message` de evento sem áudio responde "Unable to open audio file" |
| `save_screenshot` | Câmera (RGB e infravermelho) e tela funcionam; `display` responde "Invalid parameters for message" |
| Callbacks no servidor online | `device_is_alive` chega por POST; o equipamento também chama `master_password.fcgi` no servidor, que o pacote não mapeia (404) |

Não existem neste modelo e firmware (respondem "Invalid command" ou "Invalid table"):

- Endpoints: `remote_led_control`, `create_or_modify_objects`, `face_template_extract_list`,
  `face_template_enroll`, `face_template_destroy`, `template_sync_init`, `template_sync_end`, `is_valid_biometry`,
  `connection_test`, `ping_test`, `nslookup_test`, `set_network_interlock`, `send_video`, `set_custom_video`,
  `remove_custom_video`, `set_osdp_installation_mode`, `upgrade_*_face_templates` acima de 10 mil, `idflex_upgrade_enterprise`,
  `export_custom_tables_metadata`, `io_state`, `is_identifying`, `get_catra_info`, `get_last_snapshot`,
  `get_hid_last_card`, `get_wiegand_card_read`, `camera_calibration_status`, `get_ntp_server`,
  `get_ntp_server_status`, `check_ip_conflict`, `get_vpn_ip`, `get_ssl_certificate`, `get_802_1X_status`,
  `get_openvpn_log`, `get_wpa_log`, `get_wpasupplicant_log`, `get_wifi_data`, `recovery_password`,
  `get_slideshow_images_list`, `get_kiosk_icons_list`, `get_phone_icon`, `get_streaming_logo`,
  `get_osdp_installation_mode`, `osdp_scbk`, `osdp_get_connection_status`, `osdp_get_output_capabilities`,
  `device_has_secbox`, `secbox_is_active`, `secbox_serial_number`, `update_secbox_firmware_version`,
  `update_secbox_firmware_status`, `get_dual_sided_status`.
- Objetos: `uhf_tags`, `access_events`, `timed_alarms`, `scheduled_unlocks`, `network_interlocking_rules`.
- Seções de configuração inteiras: `barras`, `bio_id`, `card_reader1`, `catra`, `energy`, `enroller`, `gpio`, `ntp`,
  `opening_times`, `osdp`, `snmp_agent`, `video_player`, `video_stream`, `w_out0`.
- `door_state`, a seção `hid` e a seção `sec_boxs` também falharam, mas eram nomes errados da biblioteca (corrigidos para
  `doors_state`, `hid_reader` e `sec_box`, confirmados no iDFace 6.13.1, abaixo, e também neste firmware).

Não testados no equipamento: reset de fábrica, `delete_admins`, escrita de rede, hora, NTP, SSL, VPN, 802.1X, Wi-Fi, OSDP e
SecBox, `reboot_recovery`, licenças, remoções em massa, schema customizado, `export_audit_logs` nesta última rodada,
acionamento de catraca, chamadas SIP, calibração e escrita de logotipo e mídia.

## Observado num iDFace real (firmware 6.13.1)

Testado em 2026-10-30, só com leituras, num segundo iDFace (serial 0M0200/00FCE4).

**Nomes corrigidos na biblioteca, confirmados:**

| Nome | Resultado | Nome antigo |
| --- | --- | --- |
| `doors_state.fcgi` | Reconhecido. Sem relé conectado, responde o erro documentado "Sec Box count message parameter is invalid", que a biblioteca devolve como exceção | `door_state`: "Invalid command" |
| Seção `hid_reader` | Os 7 parâmetros de `HidSettings` | `hid`: nenhum parâmetro |
| `out_mode` em `sec_box` | Existe (vazio, o padrão); `wiegand_format_size` não existe neste modelo | `sec_boxs`: nenhum parâmetro |

**Existem neste firmware, ainda sem modelo tipado na biblioteca** (usáveis por `SendAsync`, `LoadObjectsAsync<JsonElement>` e
`GetConfigurationAsync`):

- `enroller_state.fcgi`: estado do cadastro remoto; a resposta traz `biometry_sate`, com o erro de digitação do firmware.
- `object_metadata.fcgi`: tipos, chaves e chaves estrangeiras de todas as tabelas.
- Campos customizados: objetos `custom_tables` (`c_users`, `c_visits`, `_visitors`), `custom_columns` e `c_users`.
- `actions.run_at`; `onvif.rtsp_video_width` e `rtsp_video_height`; `general.auto_reboot`.
- Em `system_information`: `auth802_1x`, `secbox_version`, `iDCloud_code` e `online_available`.

**Não existem neste modelo e firmware:** `get_catra_info`, `get_slideshow_images_list`, `get_kiosk_icons_list`, os objetos
`contact_groups` e `kiosk_buttons`, as seções `w_in0`, `bio_module` e `guiFaceID`, os parâmetros das portas 2 a 4 (o iDFace
tem um relé), os parâmetros `totp_*` e `curl_bearer_token`/`curl_pinned_certificate` (entraram no firmware 6.22, depois deste).

**Sem conclusão:** `get_osdp_installation_mode` responde "No reply": o comando existe, mas não havia OSDP conectado.

## A validar em equipamento real

- Os nomes de módulo inferidos (Energia, RS485, RFID, OSDP) e os tipos dos parâmetros sem descrição.
- Em que seção ficam os parâmetros `totp_*` do QR Code e os `curl_*` dos callbacks (precisa de firmware 6.22 ou mais novo).
- O formato do resultado de `export_objects` e do corpo de `template_create` (não descritos).

## REP iDClass

Levantamento feito em 2026-10-30 sobre a [documentação da API do iDClass](https://www.controlid.com.br/suporte/api_idclass_latest.html)
(versão 4.0.1; ela fica em `/suporte/`, não em `/docs/`, que responde 403). São **47 comandos**, todos com método no
`RepClient`: 45 com exemplo de URL, mais `load_company` e `get_system_network`, que só aparecem descritos. A lista é a
mesma do teste `RepDocumentationCoverageTests`.

| Seção | Comando | Método |
| --- | --- | --- |
| Sessão | `login`, `logout` | `LoginAsync()`, `LogoutAsync()` |
| Sessão | `session_is_valid` | `IsSessionValidAsync()` |
| Sessão | `change_login` | `ChangeLoginAsync(login, senha)` (manda a confirmação igual à senha) |
| Usuários | `add_users` | `AddUsersAsync(usuarios)` e `AddUsersAsync(usuarios, doMatch)` |
| Usuários | `count_users` | `CountUsersAsync()` |
| Usuários | `load_users` | `LoadUsersAsync(limit, offset)`, `GetAllUsersAsync()`, `EnumerateUsersAsync()`, `GetUsersAsync(identificadores)` |
| Usuários | `update_users` | `UpdateUsersAsync(alteracoes, doMatch)` |
| Usuários | `remove_users` | `RemoveUsersAsync(identificadores)` |
| Usuários | `import_users_csv` | `ImportUsersCsvAsync(csv)` |
| Usuários | `export_users_csv` | `ExportUsersCsvAsync()` |
| Usuários | `remove_admins` | `RemoveAdminsAsync(DataLossConfirmation.Confirmed)` |
| Empregador | `load_company`, `edit_company` | `GetCompanyAsync()`, `SetCompanyAsync(empregador)` |
| Sistema | `get_system_information` | `GetSystemInformationAsync()` |
| Sistema | `get_about` | `GetAboutAsync()` (com `ApiRevision`) |
| Sistema | `get_info` | `GetInfoAsync()` |
| Sistema | `get_system_configuration` | `GetSystemConfigurationAsync()` |
| Sistema | `set_buzzer_beep` | `SetBeepEnabledAsync(bool)` |
| Sistema | `set_animation_screen` | `SetAnimationEnabledAsync(bool)` |
| Sistema | `set_ticket_size` | `SetEconomicReceiptEnabledAsync(bool)` |
| Sistema | `set_identification_type` | `SetOneToOneIdentificationAsync(bool)` |
| Sistema | `get_idcloud`, `set_idcloud` | `GetIdCloudEnabledAsync()`, `SetIdCloudEnabledAsync(bool)` |
| Sistema | `get_public_key` | `GetPublicKeyAsync()` |
| Sistema | `get_coil_paper`, `set_coil_paper` | `GetCoilPaperAsync()`, `SetCoilPaperAsync(int)` |
| Sistema | `get_system_network`, `set_system_network` | `GetNetworkAsync()`, `SetNetworkAsync(rede)` |
| Sistema | `get_system_daylight_saving_time`, `set_system_daylight_saving_time` | `GetDaylightSavingTimeAsync()`, `SetDaylightSavingTimeAsync(periodo)` |
| Sistema | `get_system_date_time`, `set_system_date_time` | `GetDateTimeAsync()`, `SetDateTimeAsync(DateTime)`; com fuso: `GetDateTimeOffsetAsync()`, `SetDateTimeAsync(DateTimeOffset)` |
| AFD | `get_afd` | `GetAfdAsync(...)`, `GetAfdFile...Async(...)`, `GetAfdAsync(RepAfdQuery)`, `OpenAfdStreamAsync()`, `EnumerateAfdRecordsAsync()` |
| Biometria | `template_extract` | `ExtractTemplateAsync(bitmap, largura, altura)` |
| Biometria | `template_merge` | `MergeTemplatesAsync(identificador, leituras)` |
| Facial | `get_facial_module_config`, `set_facial_module_config` | `GetFacialModuleConfigAsync()`, `SetFacialModuleConfigAsync(config)` |
| Facial | `set_facial_limit` | `SetFacialLimitAsync(senha)` |
| Facial | `get_about_facial` | `GetAboutFacialAsync()` |
| Facial | `facial_enroller_state` | `GetFacialEnrollerStateAsync()` |
| Facial | `remote_enroll`, `cancel_remote_enroll` | `StartRemoteEnrollAsync(cpf)`, `CancelRemoteEnrollAsync()` |
| Facial | `user_set_image`, `user_get_image`, `user_destroy_image` | `SetUserImageAsync(cpf, foto)`, `GetUserImageAsync(cpf)`, `DeleteUserImageAsync(cpf)` |
| Facial | `user_import_image` | `ImportUserImageAsync(cpf, foto)` |

### Revisões do firmware

A documentação numera a API pela versão do firmware em hexadecimal (`get_about` devolve em decimal; `RepAbout.ApiRevision`
converte: 260 → 104).

| Revisão | O que mudou na API |
| --- | --- |
| 101 (257) | `mode=671`: AFD da Portaria 671, fuso horário na data e hora, CPF no lugar do PIS |
| 102 (258) | APIs faciais (fotos, cadastro remoto, configuração, licença), `do_match`, `remove_faces`, `image`/`image_timestamp`, `face` no `load_users`, `isFacial`, DHCP e porta na rede |
| 104 (260) | `cpf_cnpj` como texto (CNPJ alfanumérico), `registration` como texto, `headerTop` no AFD |

### Divergências da documentação e como foram tratadas

| Onde | Divergência | Decisão |
| --- | --- | --- |
| `get_system_network` | A resposta traz `DNS`; o exemplo de `set_system_network` manda `dns` | Lê as duas (sem diferenciar maiúsculas); grava `dns` |
| `get/set_system_network` | A tabela diz `use_dhpc`; o exemplo e o changelog dizem `use_dhcp` | Lê as duas; grava `use_dhcp`, sempre (o REP assume `false` se faltar) |
| `edit_company` | `cpf_cnpj` só aceita texto a partir da revisão 104 | Só dígitos vão como número (todas as revisões); com letras, como texto |
| `load_company` | `cpf_cnpj` vem número antes da revisão 104 e texto depois | Lê os dois como texto |
| APIs faciais | Exigem `mode=671` mesmo num cliente no modo legado | Sempre mandam `mode=671` |
| `get_afd` | Sem `headerTop`, a ordem é corpo, assinatura, cabeçalho e nome do arquivo | O parser lê em qualquer ordem; `RepAfdQuery.HeaderTop` pede o cabeçalho no começo |
| `get_afd` em stream | Lido aos poucos, não dá para testar se o texto é UTF-8 válido | Charset da resposta ou, sem ele, ISO-8859-1 (o das portarias) |
| `template_merge`, `template_extract` | Respostas não documentadas | `template` (e `quality` na extração), como no `template_extract` da linha de acesso |
| `user_set_image`, `user_import_image` | Respostas não documentadas | Sem retorno; erro do REP vira exceção |
| `get_system_daylight_saving_time` | Não diz o que volta sem horário de verão | Data inválida (ex.: zeros) vira `null` |

### A validar em equipamento real

Nenhum REP iDClass foi testado ainda: tudo acima segue a documentação e o mesmo transporte já validado na linha de
acesso. Ao testar, registre aqui o modelo e a revisão, em especial: as respostas não documentadas da tabela acima, o
formato do CSV de usuários, o `headerTop` em firmware anterior à 104 e o que `get_system_daylight_saving_time` devolve sem
horário de verão.
