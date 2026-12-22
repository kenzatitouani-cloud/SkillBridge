import React, { useState } from 'react';
import { router } from 'expo-router';
import {
  ActivityIndicator, Alert, KeyboardAvoidingView, Platform,
  ScrollView, StyleSheet, Text, TextInput, TouchableOpacity
} from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { login, register } from '../lib/auth';

export default function RegisterScreen() {
  const [fullName, setFullName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [bio, setBio] = useState('');
  const [education, setEducation] = useState('');
  const [location, setLocation] = useState('');
  const [loading, setLoading] = useState(false);

  const handleRegister = async () => {
    if (!fullName.trim() || !email.trim() || !password || !confirmPassword) {
      Alert.alert('Champs obligatoires', 'Remplis le nom, l’email et les deux mots de passe.');
      return;
    }

    if (password.length < 8) {
      Alert.alert('Mot de passe invalide', 'Le mot de passe doit contenir au moins 8 caractères.');
      return;
    }

    if (password !== confirmPassword) {
      Alert.alert('Confirmation incorrecte', 'Les deux mots de passe ne correspondent pas.');
      return;
    }

    try {
      setLoading(true);
      await register({ fullName, email, password, confirmPassword, bio, education, location });
      await login(email, password);
      router.replace('/dashboard');
    } catch (error) {
      Alert.alert('Inscription impossible', error instanceof Error ? error.message : 'Une erreur est survenue.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <SafeAreaView style={styles.safe}>
      <KeyboardAvoidingView style={{ flex: 1 }} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
        <ScrollView contentContainerStyle={styles.container} keyboardShouldPersistTaps="handled">
          <TouchableOpacity onPress={() => router.back()}><Text style={styles.back}>← Retour</Text></TouchableOpacity>
          <Text style={styles.title}>Create account</Text>
          <Text style={styles.subtitle}>Rejoins la communauté SkillBridge.</Text>

          <Text style={styles.label}>Nom complet *</Text>
          <TextInput style={styles.input} placeholder="Ton nom complet" value={fullName} onChangeText={setFullName} />

          <Text style={styles.label}>Adresse email *</Text>
          <TextInput style={styles.input} placeholder="exemple@email.com" value={email} onChangeText={setEmail} keyboardType="email-address" autoCapitalize="none" />

          <Text style={styles.label}>Mot de passe *</Text>
          <TextInput style={styles.input} placeholder="8 caractères minimum" value={password} onChangeText={setPassword} secureTextEntry />

          <Text style={styles.label}>Confirmer le mot de passe *</Text>
          <TextInput style={styles.input} placeholder="Confirme ton mot de passe" value={confirmPassword} onChangeText={setConfirmPassword} secureTextEntry />

          <Text style={styles.label}>Bio</Text>
          <TextInput style={[styles.input, styles.multiline]} placeholder="Présente-toi (facultatif)" value={bio} onChangeText={setBio} multiline maxLength={500} />

          <Text style={styles.label}>Formation</Text>
          <TextInput style={styles.input} placeholder="Ta formation (facultatif)" value={education} onChangeText={setEducation} />

          <Text style={styles.label}>Ville</Text>
          <TextInput style={styles.input} placeholder="Ta ville (facultatif)" value={location} onChangeText={setLocation} />

          <TouchableOpacity style={styles.button} onPress={handleRegister} disabled={loading}>
            {loading ? <ActivityIndicator color="#FFFFFF" /> : <Text style={styles.buttonText}>Créer mon compte →</Text>}
          </TouchableOpacity>

          <TouchableOpacity onPress={() => router.replace('/login')} style={styles.loginLink}>
            <Text style={styles.loginText}>Déjà membre ? Se connecter</Text>
          </TouchableOpacity>
        </ScrollView>
      </KeyboardAvoidingView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: '#F8F9FF' },
  container: { flexGrow: 1, padding: 25, paddingBottom: 40 },
  back: { color: '#6D7FE8', fontSize: 15, fontWeight: '700', marginBottom: 25 },
  title: { color: '#202944', fontSize: 30, fontWeight: '900' },
  subtitle: { color: '#858CA0', fontSize: 14, marginTop: 8, marginBottom: 22 },
  label: { color: '#303A56', fontSize: 13, fontWeight: '800', marginBottom: 8, marginTop: 13 },
  input: { height: 51, borderWidth: 1, borderColor: '#E0E3F1', borderRadius: 13, paddingHorizontal: 15, color: '#202944', backgroundColor: '#FFFFFF', fontSize: 14 },
  multiline: { height: 85, paddingTop: 13, textAlignVertical: 'top' },
  button: { height: 55, borderRadius: 16, backgroundColor: '#6D7FE8', alignItems: 'center', justifyContent: 'center', marginTop: 27 },
  buttonText: { color: '#FFFFFF', fontSize: 15, fontWeight: '800' },
  loginLink: { alignItems: 'center', marginTop: 22 },
  loginText: { color: '#7969DF', fontWeight: '800', fontSize: 13 },
});
