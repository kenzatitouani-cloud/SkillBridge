import React, { useState } from 'react';
import { router } from 'expo-router';
import {
  ActivityIndicator, Alert, KeyboardAvoidingView, Platform,
  ScrollView, StyleSheet, Text, TextInput, TouchableOpacity, View
} from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { login } from '../lib/auth';

export default function LoginScreen() {
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [loading, setLoading] = useState(false);

  const handleLogin = async () => {
    if (!email.trim() || !password) {
      Alert.alert('Champs obligatoires', 'Saisis ton email et ton mot de passe.');
      return;
    }

    try {
      setLoading(true);
      await login(email, password);
      router.replace('/dashboard');
    } catch (error) {
      Alert.alert('Connexion impossible', error instanceof Error ? error.message : 'Une erreur est survenue.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <SafeAreaView style={styles.safe}>
      <KeyboardAvoidingView style={{ flex: 1 }} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
        <ScrollView contentContainerStyle={styles.container} keyboardShouldPersistTaps="handled">
          <TouchableOpacity onPress={() => router.back()}><Text style={styles.back}>← Retour</Text></TouchableOpacity>
          <View style={styles.logo}><Text style={styles.logoText}>S</Text></View>
          <Text style={styles.brand}>Welcome back!</Text>
          <Text style={styles.subtitle}>Connecte-toi à ton compte SkillBridge.</Text>

          <Text style={styles.label}>Adresse email</Text>
          <TextInput
            style={styles.input}
            placeholder="exemple@email.com"
            placeholderTextColor="#A0A5B5"
            value={email}
            onChangeText={setEmail}
            keyboardType="email-address"
            autoCapitalize="none"
            autoCorrect={false}
          />

          <Text style={styles.label}>Mot de passe</Text>
          <TextInput
            style={styles.input}
            placeholder="Ton mot de passe"
            placeholderTextColor="#A0A5B5"
            value={password}
            onChangeText={setPassword}
            secureTextEntry
            autoCapitalize="none"
          />

          <TouchableOpacity style={styles.button} onPress={handleLogin} disabled={loading}>
            {loading ? <ActivityIndicator color="#FFFFFF" /> : <Text style={styles.buttonText}>Se connecter →</Text>}
          </TouchableOpacity>

          <View style={styles.bottom}>
            <Text style={styles.bottomText}>Tu n'as pas encore de compte ? </Text>
            <TouchableOpacity onPress={() => router.push('/register')}><Text style={styles.link}>Créer un compte</Text></TouchableOpacity>
          </View>
        </ScrollView>
      </KeyboardAvoidingView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: '#F8F9FF' },
  container: { flexGrow: 1, padding: 26, justifyContent: 'center' },
  back: { color: '#6D7FE8', fontSize: 15, fontWeight: '700', marginBottom: 35 },
  logo: { width: 58, height: 58, borderRadius: 19, backgroundColor: '#648FF0', alignItems: 'center', justifyContent: 'center', marginBottom: 22 },
  logoText: { color: '#FFFFFF', fontSize: 38, fontWeight: '900' },
  brand: { color: '#202944', fontSize: 30, fontWeight: '900' },
  subtitle: { color: '#858CA0', fontSize: 14, marginTop: 8, marginBottom: 35 },
  label: { color: '#303A56', fontSize: 13, fontWeight: '800', marginBottom: 9, marginTop: 15 },
  input: { height: 54, borderWidth: 1, borderColor: '#E0E3F1', borderRadius: 14, paddingHorizontal: 16, color: '#202944', backgroundColor: '#FFFFFF', fontSize: 15 },
  button: { height: 56, borderRadius: 16, backgroundColor: '#6D7FE8', alignItems: 'center', justifyContent: 'center', marginTop: 30 },
  buttonText: { color: '#FFFFFF', fontSize: 16, fontWeight: '800' },
  bottom: { flexDirection: 'row', justifyContent: 'center', flexWrap: 'wrap', marginTop: 25 },
  bottomText: { color: '#858CA0', fontSize: 13 },
  link: { color: '#7969DF', fontSize: 13, fontWeight: '800' },
});
