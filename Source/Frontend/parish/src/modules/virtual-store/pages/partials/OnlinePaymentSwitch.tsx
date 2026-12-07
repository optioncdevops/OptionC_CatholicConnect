import { notify } from '@app/components/feedback'
import { CommonSwitch } from '@app/components/formControls'
import { Row, Show, Text } from '@app/components/layout'
import { usePaymentSettings, useSavePaymentSettings } from '../../hooks/useStorePayment'
import { InfoTip } from './InfoTip'

export interface OnlinePaymentSwitchProps {
  pageTitle: string
  /** True with Read/Write on the Store Online Payment feature (126): the switch can be changed. */
  canWrite: boolean
}

/**
 * The Online Payment Enabled switch, shown on the Store section of the Store Settings. It belongs to the Payment Settings (feature 126), not to the store form, so a change is saved at once
 * with the hold minutes the parish already has; the API refuses to turn it on until the merchant account is ready and answers with the reason; the switch stays off until the account has a key, is active and takes cards.
 */
export function OnlinePaymentSwitch({ pageTitle, canWrite }: OnlinePaymentSwitchProps) {
  //#region Hooks
  const setting = usePaymentSettings(true)
  const save = useSavePaymentSettings()
  //#endregion

  //#region Handlers
  const change = (checked: boolean) => {
    if (!setting.data) return
    save.mutate({ onlinePaymentEnabled: checked, allowPayAtPickup: false, paymentHoldMinutes: setting.data.paymentHoldMinutes }, {
      onSuccess: (result) => { notify.result(pageTitle, result) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }
  /** The API says whether the parish can take payments; turning the switch off is always allowed. */
  const accountReady = (setting.data?.hasKey ?? false) && (setting.data?.isActive ?? false) && (setting.data?.isCardEnabled ?? false)
  const blocked = !accountReady && !(setting.data?.onlinePaymentEnabled ?? false)
  //#endregion

  //#region Render
  return (
    <Show when={setting.data}>
      <Row gap={2}>
        <CommonSwitch name="chkOnlinePaymentEnabled" label="Online Payment Enabled" checked={setting.data?.onlinePaymentEnabled ?? false} disabled={!canWrite || save.isPending || blocked} onCheckedChange={change} />
        <InfoTip text="Members place their orders and pay for them online by card. Needs a ready merchant account. While it is off, members cannot place orders." />
        <Show when={blocked}>
          <Text id="txtOnlinePaymentNotReady" tone="muted">Online payment is not ready. Save the MattMoney Organization Id and a payment method in General Settings, and ask the administrator to set the MattMoney keys on the server.</Text>
        </Show>
      </Row>
    </Show>
  )
  //#endregion
}
