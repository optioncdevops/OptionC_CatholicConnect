import { Check } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Fact, Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner, PrimaryCard, SecondaryCard } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { idToText } from '@app/utilities/valueConvert'
import { useAccounts, useChooseAccount } from '../hooks/useSignIn'
import type { AccountResult } from '../types/SignIn.types'
import { accountPlaces, isCurrentAccount, PORTAL_ROLE_LABELS, SIGN_IN_PATHS } from '../utils/signInUtils'

const PAGE_TITLE = 'Choose Your Account'

/**
 * The accounts of a person who has more than one in Job Portal (a parish user who is also a parishioner, a poster of two places): each shows its role and
 * place (diocese, deanery, parish, organization). Choosing one asks the API for a token of that account, keeps it and opens the dashboard. The launch opens
 * this page when the API says a choice is needed; the Switch Account button of the top bar opens it later.
 */
export default function ChooseAccountPage() {
  //#region Hooks
  const navigate = useNavigate()
  const user = useSession((state) => state.user)
  const login = useSession((state) => state.login)
  const { data: accounts, isLoading, error } = useAccounts()
  const choose = useChooseAccount()
  //#endregion

  //#region Handlers
  const handleChoose = (account: AccountResult) => {
    choose.mutate({ accountId: account.accountId }, {
      onSuccess: (result) => {
        login(result.data.token, result.data.user, [], result.data.menu)
        notify.result(PAGE_TITLE, result)
        void navigate(SIGN_IN_PATHS.home, { replace: true })
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader title={PAGE_TITLE} />
      <Show when={!error} fallback={<Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>}>
        <Show when={!isLoading} fallback={<PageSpinner />}>
          <PrimaryCard id="cardAccounts" title="Your Accounts">
            <Grid cols={2}>
              {(accounts ?? []).map((account) => {
                const idKey = idToText(account.accountId)
                const current = isCurrentAccount(account, user)
                const chosen = choose.isPending && choose.variables.accountId === account.accountId
                return (
                  <SecondaryCard
                    key={account.accountId}
                    id={`cardAccount${idKey}`}
                    title={PORTAL_ROLE_LABELS[account.portalRole]}
                    actions={current ? <Badge tone="success">Current Account</Badge> : undefined}
                    footer={
                      <Button id={`btnChooseAccount${idKey}`} variant={current ? 'outline' : 'primary'} startIcon={<Icon as={Check} />} loading={chosen} disabled={choose.isPending && !chosen} onClick={() => { handleChoose(account) }}>
                        Use This Account
                      </Button>
                    }
                  >
                    <Grid cols={2}>
                      {accountPlaces(account).map((place) => (
                        <Fact key={place.key} id={`txtAccount${idKey}${place.label}`} label={place.label} value={place.value} />
                      ))}
                    </Grid>
                  </SecondaryCard>
                )
              })}
            </Grid>
          </PrimaryCard>
        </Show>
      </Show>
    </Stack>
  )
  //#endregion
}
