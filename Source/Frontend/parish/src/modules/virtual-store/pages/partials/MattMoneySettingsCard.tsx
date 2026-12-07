import { errorMessage } from '@app/api/unwrapEnvelope'
import { Alert, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { usePaymentAccount } from '../../hooks/useStorePayment'
import { STORE_PAYMENT_PATHS } from '../../utils/storePaymentUtils'
import { PaymentAccountForm } from './PaymentAccountForm'

export interface MattMoneySettingsCardProps {
  pageTitle: string
}

/**
 * The MattMoney settings of the parish for another page (General Settings): the same form as the Virtual Store used to show under Online Payment. It reads the account itself and follows the
 * Store Online Payment right (feature 126): nothing is shown without Read, and the form is saved only with Read/Write.
 */
export function MattMoneySettingsCard({ pageTitle }: MattMoneySettingsCardProps) {
  //#region Hooks
  const access = useFeatureAccess(STORE_PAYMENT_PATHS.rights)
  const account = usePaymentAccount(access.canRead)
  //#endregion

  //#region Render
  if (!access.canRead) return null
  if (account.isLoading) return <PageSpinner />
  if (account.error || !account.data) return <Alert tone="danger" title={pageTitle}>{errorMessage(account.error)}</Alert>
  return <PaymentAccountForm pageTitle={pageTitle} account={account.data} canWrite={access.canWrite} />
  //#endregion
}
