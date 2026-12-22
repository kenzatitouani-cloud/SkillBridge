import React, { useEffect, useState } from 'react';
import {
  ActivityIndicator, Alert, KeyboardAvoidingView, Platform,
  ScrollView, StyleSheet, Text, TextInput, TouchableOpacity, View
} from 'react-native';
import { router } from 'expo-router';
import { SafeAreaView } from 'react-native-safe-area-context';
import { getMyProfile, updateMyProfile, ProfileUpdate } from '../lib/auth';

export default function EditProfileScreen() {
  const [form, setForm] = useState<ProfileUpdate>({
    fullName: '', email: '', bio: '', education: '', location: '',
    experience: '', specialty: '', portfolioUrl: '', availability: '',
    rateType: '', desiredRate: null,
  });
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    getMyProfile()
      .then(profile => {
        setForm({
          fullName: profile.fullName || '',
          email: profile.email || '',
          bio: profile.bio || '',
          education: profile.education || '',
          location: profile.location || '',
          experience: profile.experience || '',
          specialty: profile.specialty || '',
          portfolioUrl: profile.portfolioUrl || '',
          availability: profile.availability || '',
          rateType: profile.rateType || '',
          desiredRate: profile.desiredRate ?? null,
        });
      })
      .catch(error => Alert.alert('Erreur', error instanceof Error ? error.message : 'Chargement impossible.'))
      .finally(() => setLoading(false));
  }, []);

  const setField = (key: keyof ProfileUpdate, value: string) => {
    setForm(current => ({ ...current, [key]: value } as ProfileUpdate));
  };

  const Field = ({
    label, field, multiline = false, keyboardType = 'default', placeholder = ''
  }: {
    label: string;
    field: keyof ProfileUpdate;
    multiline?: boolean;
    keyboardType?: 'default' | 'email-address' | 'url' | 'numeric';
    placeholder?: string;
  }) => (
    <View style={styles.field}>
      <Text style={styles.label}>{label}</Text>
      <TextInput
        style={[styles.input, multiline && styles.multiline]}
        value={form[field] === null ? '' : String(form[field] ?? '')}
        onChangeText={value => setField(field, value)}
        placeholder={placeholder || label}
        placeholderTextColor="#A5AABC"
        multiline={multiline}
        keyboardType={keyboardType}
        autoCapitalize={field === 'email' || field === 'portfolioUrl' ? 'none' : 'sentences'}
      />
    </View>
  );

  const save = async () => {
    if (!form.fullName.trim() || !form.email.trim()) {
      Alert.alert('Champs obligatoires', 'Le nom complet et l’adresse email sont obligatoires.');
      return;
    }

    setSaving(true);
    try {
      const rate = form.desiredRate === null || String(form.desiredRate).trim() === ''
        ? null
        : Number(form.desiredRate);

      if (rate !== null && (!Number.isFinite(rate) || rate < 0)) {
        Alert.alert('Tarif invalide', 'Saisis un tarif numérique positif.');
        return;
      }

      await updateMyProfile({ ...form, desiredRate: rate });
      Alert.alert('Profil enregistré', 'Tes informations ont été mises à jour.', [
        { text: 'OK', onPress: () => router.replace('/profile') }
      ]);
    } catch (error) {
      Alert.alert('Échec de la sauvegarde', error instanceof Error ? error.message : 'Une erreur est survenue.');
    } finally {
      setSaving(false);
    }
  };

  if (loading) {
    return (
      <SafeAreaView style={styles.loading}>
        <ActivityIndicator size="large" color="#6D7FE8" />
        <Text style={styles.loadingText}>Chargement des informations...</Text>
      </SafeAreaView>
    );
  }

  return (
    <SafeAreaView style={styles.safe}>
      <KeyboardAvoidingView style={{ flex: 1 }} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
        <ScrollView contentContainerStyle={styles.container} keyboardShouldPersistTaps="handled">
          <TouchableOpacity onPress={() => router.back()}>
            <Text style={styles.back}>‹  Retour au profil</Text>
          </TouchableOpacity>

          <Text style={styles.title}>Modifier mon profil</Text>
          <Text style={styles.subtitle}>Mets à jour tes informations SkillBridge.</Text>

          <View style={styles.card}>
            <Text style={styles.section}>INFORMATIONS PERSONNELLES</Text>
            <Field label="Nom complet *" field="fullName" />
            <Field label="Adresse email *" field="email" keyboardType="email-address" />
            <Field label="Localisation" field="location" placeholder="Ex. Casablanca" />
            <Field label="Formation" field="education" placeholder="Ex. Génie informatique" />
            <Field label="À propos de moi" field="bio" multiline />
          </View>

          <View style={styles.card}>
            <Text style={styles.section}>INFORMATIONS PROFESSIONNELLES</Text>
            <Field label="Spécialité" field="specialty" placeholder="Ex. Développement web" />
            <Field label="Expérience" field="experience" placeholder="Ex. 2 ans" />
            <Field label="Disponibilité" field="availability" placeholder="Ex. Temps partiel" />
            <Field label="Type de rémunération" field="rateType" placeholder="Ex. Horaire ou forfait" />
            <Field label="Tarif souhaité" field="desiredRate" keyboardType="numeric" placeholder="Ex. 200" />
            <Field label="Lien du portfolio" field="portfolioUrl" keyboardType="url" placeholder="https://..." />
          </View>

          <TouchableOpacity style={[styles.save, saving && styles.disabled]} onPress={save} disabled={saving}>
            {saving
              ? <ActivityIndicator color="#FFFFFF" />
              : <Text style={styles.saveText}>Enregistrer les modifications</Text>}
          </TouchableOpacity>

          <TouchableOpacity style={styles.cancel} onPress={() => router.back()} disabled={saving}>
            <Text style={styles.cancelText}>Annuler</Text>
          </TouchableOpacity>
        </ScrollView>
      </KeyboardAvoidingView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: '#F7F8FE' },
  loading: { flex: 1, backgroundColor: '#F7F8FE', alignItems: 'center', justifyContent: 'center' },
  loadingText: { color: '#858CA0', marginTop: 12 },
  container: { padding: 20, paddingBottom: 40 },
  back: { color: '#687DE5', fontWeight: '800', fontSize: 14, marginBottom: 22 },
  title: { color: '#202944', fontSize: 27, fontWeight: '900' },
  subtitle: { color: '#858CA0', fontSize: 14, marginTop: 7, marginBottom: 23 },
  card: { backgroundColor: '#FFFFFF', borderRadius: 19, padding: 18, borderWidth: 1, borderColor: '#ECEEFF', marginBottom: 16 },
  section: { color: '#8870E6', fontSize: 11, fontWeight: '900', letterSpacing: 1.1, marginBottom: 17 },
  field: { marginBottom: 15 },
  label: { color: '#59627A', fontSize: 12, fontWeight: '700', marginBottom: 7 },
  input: { backgroundColor: '#FAFBFF', borderWidth: 1, borderColor: '#E7EAF5', borderRadius: 12, paddingHorizontal: 13, paddingVertical: 12, color: '#303A56', fontSize: 14 },
  multiline: { minHeight: 95, textAlignVertical: 'top' },
  save: { backgroundColor: '#6D7FE8', borderRadius: 14, padding: 16, alignItems: 'center', marginTop: 5 },
  disabled: { opacity: 0.7 },
  saveText: { color: '#FFFFFF', fontSize: 14, fontWeight: '900' },
  cancel: { padding: 15, alignItems: 'center' },
  cancelText: { color: '#7B8297', fontWeight: '700' },
});
