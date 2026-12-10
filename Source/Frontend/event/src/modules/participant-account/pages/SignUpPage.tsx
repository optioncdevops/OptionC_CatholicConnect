import { useCallback, useEffect, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormNativeSelect, FormRequiredNote, FormSection, FormSelect, FormTextField, FormAddressLines, CaptchaField } from '@app/components/form'
import { NarrowColumn, PageHeader, Text } from '@app/components/layout'
import { Button } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useDebounce } from '@app/hooks/useDebounce'
import { appConfig } from '@app/config/app.config'
import { useSession } from '@app/stores/sessionStore'
import { useParticipantSession } from '@modules/participant-session'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { useCaptcha, useCountries, useSendCode, useSignIn, useSignUp, useStates } from '../hooks/useAccount'
import type { SignUpFormValues } from '../types/Account.types'
import { emptySignUp, toCountryOptions, toCountryQuery, toGenderOptions, toReturnState, toSignUpInput, toStateOptions, toStateQuery } from '../utils/accountUtils'
import { ACCOUNT_FIELD_LIMITS, signUpSchema } from '../validators/Account.validator'

const PAGE_TITLE = 'Create Account'
const VERIFY_TITLE = 'Verify Email'

/**
 * Participant sign-up: one account per e-mail. The answer is the same for a new and a used e-mail and no session is made: the participant is sent to Sign In next. The country and the state are searched on the server; a state that does not
 * belong to the chosen country is cleared. The form shows the built-in image captcha of the API and sends the identifier of the image with the typed characters. A new account is signed in and sent to Verify Email with the code already mailed.
 */
function SignUpForm() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const signUp = useSignUp()
  const signIn = useSignIn()
  const sendCode = useSendCode()
  const captcha = useCaptcha()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [countrySearch, setCountrySearch] = useState('')
  const [stateSearch, setStateSearch] = useState('')
  const debouncedCountrySearch = useDebounce(countrySearch, appConfig.searchDebounceMs)
  const debouncedStateSearch = useDebounce(stateSearch, appConfig.searchDebounceMs)
  //#endregion

  //#region Form
  const schema = useMemo(() => signUpSchema(todayIsoDate()), [])
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<SignUpFormValues>({ resolver: zodResolver(schema), defaultValues: emptySignUp() })
  const countryId = useWatch({ control, name: 'countryId' })
  const stateId = useWatch({ control, name: 'stateId' })
  const countries = useCountries(toCountryQuery(debouncedCountrySearch))
  const states = useStates(toStateQuery(countryId, debouncedStateSearch))
  //#endregion

  //#region Functions
  const clearState = useCallback(() => { setValue('stateId', '') }, [setValue])
  const stateOptions = toStateOptions(states.data)
  //#endregion

  //#region Effects
  useClearStaleValue(countryId === '' && stateId !== '', stateId !== '', clearState)
  // A toast of the page the visitor came from (a refused ticket choice) must not follow them here.
  useEffect(() => { notify.dismissAll() }, [])
  //#endregion

  //#region Handlers
  const onValid = async (values: SignUpFormValues) => {
    setFormError(undefined)
    try {
      const result = await signUp.mutateAsync(toSignUpInput(values, captcha.data?.captchaId ?? ''))
      notify.result(PAGE_TITLE, result)
      // A used e-mail is refused by the API (409, shown in the form, QA D66), so only a new account reaches this point and is signed in with the typed credentials: the participant goes straight
      // on to what they came for; if that sign-in fails the participant is sent to Sign In.
      try {
        const answer = await signIn.mutateAsync({ email: values.email.trim(), password: values.password })
        if (answer.data.participant.isEmailVerified) {
          const back = toReturnState(location.state)
          void navigate(back.from ?? '/my-events', { replace: true, state: back.fromState })
        } else {
          // A new account is not verified: the code is mailed now and the participant goes straight to Verify Email.
          try {
            notify.result(VERIFY_TITLE, await sendCode.mutateAsync())
          } catch (e) {
            notify.failure(VERIFY_TITLE, e)
          }
          void navigate('/verify-email', { replace: true, state: location.state })
        }
      } catch {
        void navigate('/sign-in', { replace: true, state: location.state })
      }
    } catch (e) {
      setFormError(errorMessage(e))
      // An image works once: a refused sign-up needs a new one.
      setValue('captchaAnswer', '')
      void captcha.refetch()
    }
  }

  const onInvalid = (errors: FieldErrors<SignUpFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <NarrowColumn>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Text tone="muted">Your name, email and a password are enough to book tickets; one account works for events of every parish.</Text>
      <Form id="formSignUp" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtSignUpRequiredNote" />
        <FormSection id="sectionSignUpAccount" title="Account">
          <FormGrid cols={2}>
            <FormTextField control={control} id="txtSignUpEmail" name="email" label="Email" type="email" autoComplete="email" autoFocus required placeholder="Enter email" maxLength={ACCOUNT_FIELD_LIMITS.email} />
            <FormTextField control={control} id="txtSignUpPhone" name="phone" label="Phone Number" type="tel" autoComplete="tel" placeholder="Enter phone number" inputFormat="phone" />
            <FormTextField control={control} id="txtSignUpPassword" name="password" label="Password" type="password" autoComplete="new-password" required placeholder="Enter password" maxLength={ACCOUNT_FIELD_LIMITS.passwordMax} />
            <FormTextField control={control} id="txtSignUpConfirmPassword" name="confirmPassword" label="Confirm Password" type="password" autoComplete="new-password" required placeholder="Enter confirm password" maxLength={ACCOUNT_FIELD_LIMITS.passwordMax} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionSignUpPerson" title="Personal Details">
          <FormGrid>
            <FormTextField control={control} id="txtSignUpFirstName" name="firstName" label="First Name" autoComplete="given-name" required placeholder="Enter first name" maxLength={ACCOUNT_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtSignUpMiddleName" name="middleName" label="Middle Name" placeholder="Enter middle name" maxLength={ACCOUNT_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtSignUpLastName" name="lastName" label="Last Name" autoComplete="family-name" required placeholder="Enter last name" maxLength={ACCOUNT_FIELD_LIMITS.name} />
            <FormTextField control={control} id="dtpSignUpDateOfBirth" name="dateOfBirth" label="Date Of Birth" type="date" placeholder="Select date of birth" max={shiftIsoDate(todayIsoDate(), 0, -1)} />
            <FormNativeSelect control={control} id="ddlSignUpGender" name="gender" label="Gender" placeholder="Select gender" options={toGenderOptions()} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionSignUpAddress" title="Address">
          <FormGrid>
            <FormAddressLines control={control} id="txtaSignUpAddress" name1="addressLine1" name2="addressLine2" label="Address" maxLength={ACCOUNT_FIELD_LIMITS.address} />
            <FormTextField control={control} id="txtSignUpCity" name="city" label="City" autoComplete="address-level2" placeholder="Enter city" maxLength={ACCOUNT_FIELD_LIMITS.city} />
            <FormTextField control={control} id="txtSignUpZipCode" name="zipCode" label="Zip Code" autoComplete="postal-code" placeholder="Enter zip code" inputFormat="zip" />
            <FormSelect control={control} id="ddlSignUpCountry" name="countryId" label="Country" placeholder="Select country" options={toCountryOptions(countries.data)} loading={countries.isFetching} onSearch={setCountrySearch} />
            <FormSelect control={control} id="ddlSignUpState" name="stateId" label="State" placeholder="Select state" options={stateOptions} loading={states.isFetching} onSearch={setStateSearch} disabled={countryId === ''} />
          </FormGrid>
        </FormSection>
        <CaptchaField id="captchaSignUp" image={captcha.data?.image} loading={captcha.isFetching} onRefresh={() => { setValue('captchaAnswer', ''); void captcha.refetch() }}>
          <FormTextField control={control} id="txtSignUpCaptcha" name="captchaAnswer" label="Characters In The Image" required autoComplete="off" placeholder="Enter the characters" maxLength={ACCOUNT_FIELD_LIMITS.captchaAnswer} />
        </CaptchaField>
        <FormActions variant="inline">
          <Button id="btnSignUpSave" type="submit" variant="primary" loading={isSubmitting || captcha.isPending}>Save</Button>
          <Button id="btnSignUpCancel" variant="outline" onClick={() => { void navigate('/sign-in') }}>Cancel</Button>
        </FormActions>
      </Form>
      <Text tone="subtle" size="sm">
        Have An Account? <Link id="lnkSignInInstead" to="/sign-in" state={location.state}>Sign In</Link>
      </Text>
    </NarrowColumn>
  )
  //#endregion
}

/**
 * The sign-up route: a visitor sees the Create Account form; a user who is already signed in when the page opens (a staff user, or a member of the event portal) is sent away at once, a staff user to the
 * Dashboard and a member to Find Events. Only the state at the opening counts: the account just created is signed in by the form, which then sends it on to Verify Email or back to the page it came from.
 */
export default function SignUpPage() {
  const [openedSignedIn] = useState(() => (useSession.getState().token ? '/' : useParticipantSession.getState().token ? '/find-events' : undefined))
  if (openedSignedIn) return <Navigate to={openedSignedIn} replace />
  return <SignUpForm />
}
