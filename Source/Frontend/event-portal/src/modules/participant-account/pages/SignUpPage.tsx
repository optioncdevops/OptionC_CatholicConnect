import { useCallback, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormNativeSelect, FormRequiredNote, FormSection, FormSelect, FormTextField } from '@app/components/form'
import { Stack, Text } from '@app/components/layout'
import { Button, Card } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useDebounce } from '@app/hooks/useDebounce'
import { appConfig } from '@app/config/app.config'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { useCountries, useSignUp, useStates } from '../hooks/useAccount'
import type { SignUpFormValues } from '../types/Account.types'
import { emptySignUp, toCountryOptions, toCountryQuery, toGenderOptions, toReturnState, toSignUpInput, toStateOptions, toStateQuery } from '../utils/accountUtils'
import { ACCOUNT_FIELD_LIMITS, signUpSchema } from '../validators/Account.validator'

const PAGE_TITLE = 'Create Account'

/**
 * Participant sign-up: one account per e-mail, signed in at once. The country and the state are searched on the server; a state that does not
 * belong to the chosen country is cleared. The account is verified later with a mailed code (Verify Email).
 */
export default function SignUpPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const signUp = useSignUp()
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
  const returnState = toReturnState(location.state)
  const clearState = useCallback(() => { setValue('stateId', '') }, [setValue])
  const stateOptions = toStateOptions(states.data)
  //#endregion

  //#region Effects
  useClearStaleValue(countryId === '' && stateId !== '', stateId !== '', clearState)
  //#endregion

  //#region Handlers
  const onValid = async (values: SignUpFormValues) => {
    setFormError(undefined)
    try {
      const result = await signUp.mutateAsync(toSignUpInput(values))
      notify.result(PAGE_TITLE, result)
      void navigate(returnState.from ?? '/my-events', { replace: true, state: returnState.fromState })
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<SignUpFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors).join(' '))
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <Card title={PAGE_TITLE} description="One account books tickets for events of every parish.">
        <Form id="formSignUp" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
          <FormRequiredNote id="txtSignUpRequiredNote" />
          <FormSection id="sectionSignUpAccount" title="Account">
            <FormGrid>
              <FormTextField control={control} id="txtSignUpEmail" name="email" label="Email" type="email" autoComplete="email" autoFocus required placeholder="Enter email" maxLength={ACCOUNT_FIELD_LIMITS.email} />
              <FormTextField control={control} id="txtSignUpPhone" name="phone" label="Phone Number" type="tel" autoComplete="tel" required placeholder="Enter phone number" maxLength={ACCOUNT_FIELD_LIMITS.phone} />
              <FormTextField control={control} id="txtSignUpPassword" name="password" label="Password" type="password" autoComplete="new-password" required placeholder="Enter password" maxLength={ACCOUNT_FIELD_LIMITS.passwordMax} hint="8 to 40 characters with an upper-case letter, a lower-case letter, a digit and a special character." />
              <FormTextField control={control} id="txtSignUpConfirmPassword" name="confirmPassword" label="Confirm Password" type="password" autoComplete="new-password" required placeholder="Enter confirm password" maxLength={ACCOUNT_FIELD_LIMITS.passwordMax} />
            </FormGrid>
          </FormSection>
          <FormSection id="sectionSignUpPerson" title="Personal Details">
            <FormGrid cols={3}>
              <FormTextField control={control} id="txtSignUpFirstName" name="firstName" label="First Name" autoComplete="given-name" required placeholder="Enter first name" maxLength={ACCOUNT_FIELD_LIMITS.name} />
              <FormTextField control={control} id="txtSignUpMiddleName" name="middleName" label="Middle Name" placeholder="Enter middle name" maxLength={ACCOUNT_FIELD_LIMITS.name} />
              <FormTextField control={control} id="txtSignUpLastName" name="lastName" label="Last Name" autoComplete="family-name" required placeholder="Enter last name" maxLength={ACCOUNT_FIELD_LIMITS.name} />
              <FormTextField control={control} id="dtpSignUpDateOfBirth" name="dateOfBirth" label="Date Of Birth" type="date" placeholder="Select date of birth" />
              <FormNativeSelect control={control} id="ddlSignUpGender" name="gender" label="Gender" placeholder="Select gender" options={toGenderOptions()} />
            </FormGrid>
          </FormSection>
          <FormSection id="sectionSignUpAddress" title="Address">
            <FormGrid>
              <FormTextField control={control} id="txtSignUpAddressLine1" name="addressLine1" label="Address Line 1" autoComplete="address-line1" required placeholder="Enter address line 1" maxLength={ACCOUNT_FIELD_LIMITS.address} />
              <FormTextField control={control} id="txtSignUpAddressLine2" name="addressLine2" label="Address Line 2" autoComplete="address-line2" placeholder="Enter address line 2" maxLength={ACCOUNT_FIELD_LIMITS.address} />
              <FormTextField control={control} id="txtSignUpCity" name="city" label="City" autoComplete="address-level2" required placeholder="Enter city" maxLength={ACCOUNT_FIELD_LIMITS.city} />
              <FormTextField control={control} id="txtSignUpZipCode" name="zipCode" label="Zip Code" autoComplete="postal-code" required placeholder="Enter zip code" maxLength={ACCOUNT_FIELD_LIMITS.zipCode} />
              <FormSelect control={control} id="ddlSignUpCountry" name="countryId" label="Country" placeholder="Select country" options={toCountryOptions(countries.data)} loading={countries.isFetching} onSearch={setCountrySearch} />
              <FormSelect control={control} id="ddlSignUpState" name="stateId" label="State" placeholder="Select state" options={stateOptions} loading={states.isFetching} onSearch={setStateSearch} disabled={countryId === ''} />
            </FormGrid>
          </FormSection>
          <FormActions>
            <Button id="btnSignUpCancel" variant="outline" onClick={() => { void navigate('/') }}>Cancel</Button>
            <Button id="btnSignUpSave" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </FormActions>
        </Form>
      </Card>
      <Text tone="subtle" size="sm">
        Have An Account? <Link id="lnkSignInInstead" to="/sign-in" state={location.state}>Sign In</Link>
      </Text>
    </Stack>
  )
  //#endregion
}
