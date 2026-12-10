import { RotateCcw } from '@app/components/icons/fontAwesome'
import type { Control } from 'react-hook-form'
import { FormSwitch, FormTextField } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon } from '@app/components/ui'
import type { AISetting, AISettingFormValues } from '../../types/AISetting.types'
import { defaultText } from '../../utils/aiSettingUtils'

/** The part of a control id that names the setting: the code, which is already PascalCase. */
const idOf = (prefix: string, setting: AISetting) => `${prefix}${setting.code}`

/**
 * One setting of the AI Settings form: the field built from the type the API sent (a number field with its range, a switch, or a text field), the description, the default, an Overridden badge when a
 * value is stored in the database, a note when a change needs a restart of the service, and the Reset To Default button of a stored value.
 */
export function AISettingField({ setting, control, canWrite, resetting, onReset }: {
  setting: AISetting
  control: Control<AISettingFormValues>
  canWrite: boolean
  resetting: boolean
  onReset: (code: string) => void
}) {
  //#region Render
  return (
    <Stack gap={2}>
      {setting.type === 'Bool' ? (
        <FormSwitch id={idOf('chk', setting)} control={control} name={setting.code} label={setting.label} />
      ) : (
        <FormTextField
          id={idOf('txt', setting)}
          control={control}
          name={setting.code}
          label={setting.label}
          required
          type={setting.type === 'Text' ? 'text' : 'number'}
          min={setting.type === 'Text' ? undefined : (setting.min ?? undefined)}
          max={setting.type === 'Text' ? undefined : (setting.max ?? undefined)}
          step={setting.type === 'Decimal' ? 'any' : 1}
          maxLength={setting.type === 'Text' ? (setting.max ?? undefined) : undefined}
          placeholder={`Enter ${setting.label.toLowerCase()}`}
          autoComplete="off"
        />
      )}
      <Text size="xs" tone="muted">{setting.description}</Text>
      <Row gap={2} wrap>
        <Text id={idOf('txtDefault', setting)} size="xs" tone="subtle">{`Default: ${defaultText(setting)}`}</Text>
        <Show when={setting.isOverridden}>
          <Badge tone="info">Overridden</Badge>
        </Show>
        <Show when={!setting.appliesLive}>
          <Text size="xs" tone="muted">Applies after the service restarts.</Text>
        </Show>
      </Row>
      <Show when={setting.isOverridden && canWrite}>
        <Row>
          <Button id={idOf('btnReset', setting)} size="xs" variant="outline" startIcon={<Icon as={RotateCcw} />} loading={resetting} onClick={() => { onReset(setting.code) }}>Reset To Default</Button>
        </Row>
      </Show>
    </Stack>
  )
  //#endregion
}
